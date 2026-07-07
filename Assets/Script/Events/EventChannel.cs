using System;
using System.Collections.Generic;

namespace GameFramework.Events
{
#if UNITY_EDITOR
    /// <summary>调试面板用的 handler 快照信息。</summary>
    public readonly struct HandlerDebugInfo
    {
        public readonly int Id;
        public readonly int Priority;
        public readonly bool Once;
        public readonly bool HasFilter;
        public readonly bool IsRef;
        public readonly string Target;

        public HandlerDebugInfo(int id, int priority, bool once, bool hasFilter, bool isRef, string target)
        {
            Id = id;
            Priority = priority;
            Once = once;
            HasFilter = hasFilter;
            IsRef = isRef;
            Target = target;
        }
    }
#endif

    /// <summary>通道抽象，用于 EventBus 按 Type 分桶存储。</summary>
    public interface IEventChannel
    {
        void Remove(int id);
        void Clear();
#if UNITY_EDITOR
        int HandlerCount { get; }
        int RefHandlerCount { get; }
        List<HandlerDebugInfo> GetDebugInfo();
#endif
    }

    /// <summary>
    /// 单一事件类型的内部通道。
    /// 维护 Action 与 Ref 两个独立 handler 列表，共用订阅 Id 注销。
    /// </summary>
    internal sealed class EventChannel<T> : IEventChannel where T : struct, IEvent
    {
        struct HandlerEntry
        {
            public int Id;
            public int Priority;
            public Action<T> Handler;
            public Func<T, bool> Filter;
            public bool Once;
            public bool Removed; // 派发中注销时延迟删除
        }

        struct RefHandlerEntry
        {
            public int Id;
            public int Priority;
            public RefEventHandler<T> Handler;
            public bool Removed;
        }

        private readonly List<HandlerEntry> _handlers = new();
        private readonly List<RefHandlerEntry> _refHandlers = new();
        private int _iterationDepth;     // Action 通道重入计数
        private bool _dirty;
        private int _refIterationDepth;  // Ref 通道重入计数
        private bool _refDirty;

        public int Add(Action<T> handler, int priority, Func<T, bool> filter, bool once, int id)
        {
            var entry = new HandlerEntry
            {
                Id = id,
                Priority = priority,
                Handler = handler,
                Filter = filter,
                Once = once,
                Removed = false
            };
            InsertSorted(_handlers, entry);
            return id;
        }

        public int AddRef(RefEventHandler<T> handler, int priority, int id)
        {
            var entry = new RefHandlerEntry
            {
                Id = id,
                Priority = priority,
                Handler = handler,
                Removed = false
            };
            InsertRefSorted(_refHandlers, entry);
            return id;
        }

        public void Send(T evt)
        {
            _iterationDepth++;
            try
            {
                // 快照 count，避免派发中新增 handler 影响本次迭代
                var count = _handlers.Count;
                for (var i = 0; i < count; i++)
                {
                    var entry = _handlers[i];
                    if (entry.Removed) continue;
                    if (entry.Filter != null && !entry.Filter(evt)) continue;

                    entry.Handler(evt);

                    if (entry.Once)
                    {
                        entry.Removed = true;
                        _handlers[i] = entry;
                        _dirty = true;
                    }
                }
            }
            finally
            {
                _iterationDepth--;
                if (_iterationDepth == 0 && _dirty) Cleanup();
            }
        }

        public void SendRef(ref T evt)
        {
            _refIterationDepth++;
            try
            {
                var count = _refHandlers.Count;
                for (var i = 0; i < count; i++)
                {
                    var entry = _refHandlers[i];
                    if (entry.Removed) continue;
                    entry.Handler(ref evt);
                }
            }
            finally
            {
                _refIterationDepth--;
                if (_refIterationDepth == 0 && _refDirty) CleanupRef();
            }
        }

        public void Remove(int id)
        {
            for (var i = 0; i < _handlers.Count; i++)
            {
                var entry = _handlers[i];
                if (entry.Id != id) continue;

                if (_iterationDepth > 0)
                {
                    entry.Removed = true;
                    _handlers[i] = entry;
                    _dirty = true;
                }
                else
                {
                    _handlers.RemoveAt(i);
                }
                return;
            }

            for (var i = 0; i < _refHandlers.Count; i++)
            {
                var entry = _refHandlers[i];
                if (entry.Id != id) continue;

                if (_refIterationDepth > 0)
                {
                    entry.Removed = true;
                    _refHandlers[i] = entry;
                    _refDirty = true;
                }
                else
                {
                    _refHandlers.RemoveAt(i);
                }
                return;
            }
        }

        public void Clear()
        {
            _handlers.Clear();
            _refHandlers.Clear();
            _dirty = false;
            _refDirty = false;
        }

        private void Cleanup()
        {
            _handlers.RemoveAll(e => e.Removed);
            _dirty = false;
        }

        private void CleanupRef()
        {
            _refHandlers.RemoveAll(e => e.Removed);
            _refDirty = false;
        }

        /// <summary>按 Priority 降序插入，相同优先级保持 FIFO。</summary>
        private static void InsertSorted(List<HandlerEntry> list, HandlerEntry entry)
        {
            var lo = 0;
            var hi = list.Count;
            while (lo < hi)
            {
                var mid = (lo + hi) >> 1;
                if (list[mid].Priority >= entry.Priority)
                    lo = mid + 1;
                else
                    hi = mid;
            }
            list.Insert(lo, entry);
        }

        private static void InsertRefSorted(List<RefHandlerEntry> list, RefHandlerEntry entry)
        {
            var lo = 0;
            var hi = list.Count;
            while (lo < hi)
            {
                var mid = (lo + hi) >> 1;
                if (list[mid].Priority >= entry.Priority)
                    lo = mid + 1;
                else
                    hi = mid;
            }
            list.Insert(lo, entry);
        }

#if UNITY_EDITOR
        public int HandlerCount => _handlers.Count;
        public int RefHandlerCount => _refHandlers.Count;

        public List<HandlerDebugInfo> GetDebugInfo()
        {
            var list = new List<HandlerDebugInfo>(_handlers.Count + _refHandlers.Count);
            foreach (var e in _handlers)
                if (!e.Removed)
                    list.Add(new HandlerDebugInfo(e.Id, e.Priority, e.Once, e.Filter != null, false,
                        DescribeTarget(e.Handler.Target, e.Handler.Method)));
            foreach (var e in _refHandlers)
                if (!e.Removed)
                    list.Add(new HandlerDebugInfo(e.Id, e.Priority, false, false, true,
                        DescribeTarget(e.Handler.Target, e.Handler.Method)));
            return list;
        }

        private static string DescribeTarget(object target, System.Reflection.MethodInfo method)
        {
            var owner = target != null ? target.GetType().Name : method.DeclaringType?.Name;
            return $"{owner}.{method.Name}";
        }
#endif
    }
}
