using System;

namespace GameFramework.Events
{
    /// <summary>订阅令牌，用于精准注销。readonly struct，零 GC。</summary>
    public readonly struct EventSubscription : IEquatable<EventSubscription>
    {
        internal readonly Type EventType;
        internal readonly int Id;

        internal EventSubscription(Type eventType, int id)
        {
            EventType = eventType;
            Id = id;
        }

        public bool Equals(EventSubscription other) => Id == other.Id && EventType == other.EventType;
        public override bool Equals(object obj) => obj is EventSubscription other && Equals(other);
        public override int GetHashCode() => Id;
        public static bool operator ==(EventSubscription a, EventSubscription b) => a.Equals(b);
        public static bool operator !=(EventSubscription a, EventSubscription b) => !a.Equals(b);
    }
}
