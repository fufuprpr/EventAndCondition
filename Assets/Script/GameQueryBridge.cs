using GameFramework.Events;

namespace GameFramework
{
    /// <summary>将通用事件同步到 GameQuery，供条件 Evaluate 读取。</summary>
    public static class GameQueryBridge
    {
        private static EventSubscription _levelSub;
        private static EventSubscription _damageSub;
        private static EventSubscription _questSub;

        public static void Register(EventBus bus)
        {
            _levelSub = bus.Register<PlayerLevelChangedEvent>(e => GameQuery.PlayerLevel = e.Level);
            _damageSub = bus.RegisterRef<CombatDamageEvent>(OnCombatDamage);
            _questSub = bus.Register<QuestCompletedEvent>(e => GameQuery.SetQuestCompleted(e.QuestId));
        }

        public static void Unregister(EventBus bus)
        {
            bus.Unregister(_levelSub);
            bus.Unregister(_damageSub);
            bus.Unregister(_questSub);
        }

        private static void OnCombatDamage(ref CombatDamageEvent evt)
        {
            GameQuery.LastCombatDamageLanded = false; // 先重置，避免上次事件残留
            GameQuery.LastCombatDamageLanded = !evt.IsCancelled;
        }
    }
}
