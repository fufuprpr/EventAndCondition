using System;
using System.Collections.Generic;

namespace GameFramework.Events
{
    /// <summary>
    /// 全局事件总线，基于 typeof(T) 分桶。
    /// 仅主线程使用，不加锁。
    /// </summary>
    public sealed class EventBus
    {
        public static EventBus Instance { get; private set; }

        /// <summary>全局派发深度上限，防止无限递归导致 StackOverflow。</summary>
        public const int MaxDepth = 5;

        private readonly Dictionary<Type, IEventChannel> _channels = new();
        private readonly List<IEventPost> _eventPosts = new();
        private readonly List<Type> _dispatchStack = new();
        private int _nextId;
        private int _globalDepth;

        /// <summary>派发完成后回调列表，供条件系统等强类型消费（零 boxing）。</summary>
        public void RegisterPost(IEventPost post)
        {
            if (post != null && !_eventPosts.Contains(post))
                _eventPosts.Add(post);
        }

        public void UnregisterPost(IEventPost post) => _eventPosts.Remove(post);

        public static void Init() => Instance = new EventBus();

        /// <summary>注册只读事件 handler。priority 越大越先执行。</summary>
        public EventSubscription Register<T>(Action<T> handler, int priority = 0, Func<T, bool> filter = null)
            where T : struct, IEvent
        {
            var id = ++_nextId;
            GetOrCreateChannel<T>().Add(handler, priority, filter, false, id);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.Register, typeof(T), $"#{id} priority={priority}");
#endif
            return new EventSubscription(typeof(T), id);
        }

        /// <summary>一次性订阅，触发后自动注销。</summary>
        public EventSubscription RegisterOnce<T>(Action<T> handler, int priority = 0, Func<T, bool> filter = null)
            where T : struct, IEvent
        {
            var id = ++_nextId;
            GetOrCreateChannel<T>().Add(handler, priority, filter, true, id);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.RegisterOnce, typeof(T), $"#{id} priority={priority}");
#endif
            return new EventSubscription(typeof(T), id);
        }

        /// <summary>注册 ref 可变事件 handler，用于查询/管线。</summary>
        public EventSubscription RegisterRef<T>(RefEventHandler<T> handler, int priority = 0)
            where T : struct, IEvent
        {
            var id = ++_nextId;
            GetOrCreateChannel<T>().AddRef(handler, priority, id);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.RegisterRef, typeof(T), $"#{id} priority={priority}");
#endif
            return new EventSubscription(typeof(T), id);
        }

        public void Unregister(EventSubscription subscription)
        {
            if (_channels.TryGetValue(subscription.EventType, out var channel))
                channel.Remove(subscription.Id);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.Unregister, subscription.EventType, $"#{subscription.Id}");
#endif
        }

        /// <summary>发送只读事件（fire-and-forget）。</summary>
        public void Send<T>(T evt) where T : struct, IEvent
        {
            _dispatchStack.Add(typeof(T));
            try
            {
                if (++_globalDepth > MaxDepth)
                    throw new InvalidOperationException(
                        $"事件递归深度超过 {MaxDepth}，疑似无限递归。调用栈: {DescribeStack()}");

                if (_channels.TryGetValue(typeof(T), out var channel))
                    ((EventChannel<T>)channel).Send(evt);
            }
            finally
            {
                _globalDepth--;
                _dispatchStack.RemoveAt(_dispatchStack.Count - 1);
            }
            
            NotifyPosts(evt);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.Send, typeof(T), DescribeEvent(evt));
#endif
        }

        private void NotifyPosts<T>(T evt) where T : struct, IEvent
        {
            for (var i = 0; i < _eventPosts.Count; i++)
                _eventPosts[i].OnEvent(evt);
        }

        /// <summary>发送可变事件，handler 通过 ref 修改 evt 字段。</summary>
        public void SendRef<T>(ref T evt) where T : struct, IEvent
        {
            _dispatchStack.Add(typeof(T));
            try
            {
                if (++_globalDepth > MaxDepth)
                    throw new InvalidOperationException(
                        $"事件递归深度超过 {MaxDepth}，疑似无限递归。调用栈: {DescribeStack()}");

                if (_channels.TryGetValue(typeof(T), out var channel))
                    ((EventChannel<T>)channel).SendRef(ref evt);
            }
            finally
            {
                _globalDepth--;
                _dispatchStack.RemoveAt(_dispatchStack.Count - 1);
            }
            
            NotifyPosts(evt);
#if UNITY_EDITOR
            if (DebugLogEnabled) RecordLog(DebugAction.SendRef, typeof(T), DescribeEvent(evt));
#endif
        }

        /// <summary>格式化当前派发调用栈，如 A -> B -> A（用于定位递归来源）。</summary>
        private string DescribeStack()
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < _dispatchStack.Count; i++)
            {
                if (i > 0) sb.Append(" -> ");
                sb.Append(_dispatchStack[i].Name);
            }
            return sb.ToString();
        }

        public void Clear()
        {
            foreach (var channel in _channels.Values)
                channel.Clear();
            _channels.Clear();
            _eventPosts.Clear();
        }

        private EventChannel<T> GetOrCreateChannel<T>() where T : struct, IEvent
        {
            if (_channels.TryGetValue(typeof(T), out var channel))
                return (EventChannel<T>)channel;

            var newChannel = new EventChannel<T>();
            _channels[typeof(T)] = newChannel;
            return newChannel;
        }

#if UNITY_EDITOR
        public enum DebugAction { Register, RegisterOnce, RegisterRef, Unregister, Send, SendRef }

        public readonly struct DebugLogEntry
        {
            public readonly DateTime Time;
            public readonly DebugAction Action;
            public readonly Type EventType;
            public readonly string Detail;

            public DebugLogEntry(DebugAction action, Type eventType, string detail)
            {
                Time = DateTime.Now;
                Action = action;
                EventType = eventType;
                Detail = detail;
            }
        }

        public const int DebugLogCapacity = 300;

        /// <summary>调试面板打开时置 true，避免非调试场景下的反射开销。</summary>
        public static bool DebugLogEnabled;

        public readonly List<DebugLogEntry> DebugLog = new();
        public IReadOnlyDictionary<Type, IEventChannel> DebugChannels => _channels;
        public int GlobalDepth => _globalDepth;
        public IReadOnlyList<Type> DispatchStack => _dispatchStack;

        private static readonly Dictionary<Type, System.Reflection.FieldInfo[]> _debugFieldCache = new();

        private void RecordLog(DebugAction action, Type eventType, string detail)
        {
            if (DebugLog.Count >= DebugLogCapacity) DebugLog.RemoveAt(0);
            DebugLog.Add(new DebugLogEntry(action, eventType, detail));
        }

        private static string DescribeEvent<T>(T evt) where T : struct, IEvent
        {
            var type = typeof(T);
            if (!_debugFieldCache.TryGetValue(type, out var fields))
            {
                fields = type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                _debugFieldCache[type] = fields;
            }
            if (fields.Length == 0) return string.Empty;

            var parts = new string[fields.Length];
            for (var i = 0; i < fields.Length; i++)
                parts[i] = $"{fields[i].Name}={fields[i].GetValue(evt)}";
            return string.Join(", ", parts);
        }
#endif
    }

    /// <summary>EventBus 派发完成后的强类型回调，避免 struct 装箱。</summary>
    public interface IEventPost
    {
        void OnEvent<T>(T evt) where T : struct, IEvent;
    }
}
