using System;
using System.Collections.Generic;
using System.Linq;
using GameFramework.Events;

namespace GameFramework.Conditions
{
    /// <summary>
    /// 条件系统入口。维护事件类型 → Trigger 索引，EventBus 派发后自动重算相关条件。
    /// 主线程使用，不加锁。
    /// </summary>
    public sealed class ConditionManager : IEventPost
    {
        public static ConditionManager Instance { get; private set; }

        public static void Init(EventBus bus)
        {
            Instance = new ConditionManager();
            bus.RegisterPost(Instance);
        }

        private readonly Dictionary<int, ConditionTrigger> _triggers = new();
        private readonly Dictionary<Type, List<ConditionTrigger>> _triggersByEvent = new();
        private readonly List<ConditionTrigger> _dispatchBuffer = new();
        private int _nextId;

        /// <summary>注册条件图，返回可用于注销的 id。</summary>
        public int Register(Condition condition, ConditionReaction reaction,
            TriggerMode mode = TriggerMode.RisingEdge, bool once = false, object userData = null)
        {
            var deps = new HashSet<Type>();
            condition.CollectEvents(deps);

            var watchEvents = new Type[deps.Count];
            deps.CopyTo(watchEvents);

            var id = ++_nextId;
            var trigger = new ConditionTrigger(this, id, condition, watchEvents, mode, once, reaction, userData);
            _triggers.Add(id, trigger);

            foreach (var t in watchEvents)
            {
                if (!_triggersByEvent.TryGetValue(t, out var list))
                {
                    list = new List<ConditionTrigger>();
                    _triggersByEvent[t] = list;
                }
                list.Add(trigger);
            }

#if UNITY_EDITOR
            if (DebugLogEnabled)
                RecordLog(DebugAction.Register, null, id, false, false, trigger.DebugDescribe());
#endif
            return id;
        }

        public void Unregister(int id)
        {
            if (!_triggers.TryGetValue(id, out var trigger)) return;
            _triggers.Remove(id);

            foreach (var t in trigger.WatchEvents)
            {
                if (!_triggersByEvent.TryGetValue(t, out var list)) continue;
                list.Remove(trigger);
                if (list.Count == 0)
                    _triggersByEvent.Remove(t);
            }

#if UNITY_EDITOR
            if (DebugLogEnabled)
                RecordLog(DebugAction.Unregister, null, id, false, false, trigger.DebugDescribe());
#endif
        }

        public void Clear()
        {
            _triggers.Clear();
            _triggersByEvent.Clear();
        }

        public void OnEvent<T>(T evt) where T : struct, IEvent
        {
            if (!_triggersByEvent.TryGetValue(typeof(T), out var list) || list.Count == 0) return;

            _dispatchBuffer.Clear();
            _dispatchBuffer.AddRange(list);

            try
            {
                foreach (var trigger in _dispatchBuffer)
                    trigger.Evaluate(typeof(T));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"ConditionManager OnEvent<{typeof(T).Name}> failed: {e}");
            }
        }

#if UNITY_EDITOR
        public enum DebugAction { Register, Unregister, Reevaluate, Fire }

        public readonly struct DebugLogEntry
        {
            public readonly DateTime Time;
            public readonly DebugAction Action;
            public readonly Type EventType;
            public readonly int TriggerId;
            public readonly bool Satisfied;
            public readonly bool Fired;
            public readonly string Detail;

            public DebugLogEntry(DebugAction action, Type eventType, int triggerId, bool satisfied, bool fired, string detail)
            {
                Time = DateTime.Now;
                Action = action;
                EventType = eventType;
                TriggerId = triggerId;
                Satisfied = satisfied;
                Fired = fired;
                Detail = detail;
            }
        }

        public readonly struct TriggerDebugInfo
        {
            public readonly int Id;
            public readonly TriggerMode Mode;
            public readonly bool Once;
            public readonly bool Satisfied;
            public readonly string Root;
            public readonly string WatchEvents;
            public readonly string UserData;

            public TriggerDebugInfo(int id, TriggerMode mode, bool once, bool satisfied, string root, string watchEvents, string userData)
            {
                Id = id;
                Mode = mode;
                Once = once;
                Satisfied = satisfied;
                Root = root;
                WatchEvents = watchEvents;
                UserData = userData;
            }
        }

        public const int DebugLogCapacity = 300;

        public static bool DebugLogEnabled;

        public readonly List<DebugLogEntry> DebugLog = new();

        public void FillTriggerDebugInfos(List<TriggerDebugInfo> output)
        {
            output.Clear();
            foreach (var kv in _triggers)
                output.Add(kv.Value.ToDebugInfo());
        }

        public void FillIndexDebugInfos(List<(Type eventType, int count, string triggerIds)> output)
        {
            output.Clear();
            foreach (var kv in _triggersByEvent.OrderBy(k => k.Key.Name))
            {
                var ids = string.Join(", ", kv.Value.Select(t => $"#{t.DebugId}"));
                output.Add((kv.Key, kv.Value.Count, ids));
            }
        }

        public void FillLiveEvaluations(List<(int id, bool satisfied, string describe)> output)
        {
            output.Clear();
            foreach (var kv in _triggers)
                output.Add(kv.Value.GetLiveDebug());
        }

        public int DebugTriggerCount => _triggers.Count;
        public int DebugIndexCount => _triggersByEvent.Count;

        public string DescribeCondition(Condition condition)
        {
            return condition.DebugDescribe();
        }

        private void RecordEvaluateLog(Type eventType, int triggerId, bool satisfied, bool fired, string detail)
        {
            if (!DebugLogEnabled) return;
            RecordLog(fired ? DebugAction.Fire : DebugAction.Reevaluate, eventType, triggerId, satisfied, fired, detail);
        }

        private void RecordLog(DebugAction action, Type eventType, int triggerId, bool satisfied, bool fired, string detail)
        {
            if (DebugLog.Count >= DebugLogCapacity) DebugLog.RemoveAt(0);
            DebugLog.Add(new DebugLogEntry(action, eventType, triggerId, satisfied, fired, detail));
        }
#endif

        #region Class
        /// <summary>绑定根条件、触发模式与回调，相关事件派发后全量重算。</summary>
        private sealed class ConditionTrigger
        {
            private readonly ConditionManager _owner;
            private readonly int _id;
            private readonly Condition _root;
            private readonly TriggerMode _mode;
            private readonly bool _once;
            private readonly ConditionReaction _reaction;
            private readonly object _userData;
            private bool _last;

            internal Type[] WatchEvents { get; }

            public ConditionTrigger(ConditionManager owner, int id, Condition root, Type[] watchEvents,
                TriggerMode mode, bool once, ConditionReaction reaction, object userData)
            {
                _owner = owner;
                _id = id;
                _root = root;
                WatchEvents = watchEvents;
                _mode = mode;
                _once = once;
                _reaction = reaction;
                _userData = userData;
                _last = _root.Evaluate();
            }

            public void Evaluate(Type eventType)
            {
                var prev = _last;
                var now = _root.Evaluate();
                var fired = ShouldFire(prev, now);
#if UNITY_EDITOR
                _owner.RecordEvaluateLog(eventType, _id, now, fired, DebugDescribe());
#endif
                if (!fired)
                {
                    _last = now;
                    return;
                }

                try
                {
                    _reaction(new ConditionArgs(_id, now, _userData));
                    if (_once) _owner.Unregister(_id);
                    _last = now;
                }
                catch
                {
                    // 回调失败时不推进边沿，允许下次重试
                }
            }

            private bool ShouldFire(bool prev, bool now) => _mode switch
            {
                TriggerMode.Level => now,
                TriggerMode.RisingEdge => !prev && now,
                TriggerMode.FallingEdge => prev && !now,
                TriggerMode.BothEdge => prev != now,
                _ => false,
            };

#if UNITY_EDITOR
            internal int DebugId => _id;
            internal string DebugDescribe() => _root.DebugDescribe();

            internal TriggerDebugInfo ToDebugInfo()
            {
                var events = new string[WatchEvents.Length];
                for (var i = 0; i < WatchEvents.Length; i++)
                    events[i] = WatchEvents[i].Name;
                return new TriggerDebugInfo(_id, _mode, _once, _last, DebugDescribe(),
                    string.Join(", ", events), _userData?.ToString() ?? "");
            }

            internal (int id, bool satisfied, string describe) GetLiveDebug()
                => (_id, _root.Evaluate(), DebugDescribe());
#endif
        }
        #endregion
    }
}
