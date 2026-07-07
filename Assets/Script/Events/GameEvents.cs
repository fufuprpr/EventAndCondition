namespace GameFramework.Events
{
    /// <summary>玩家等级变更。</summary>
    public readonly struct PlayerLevelChangedEvent : IEvent
    {
        public readonly int Level;
        public PlayerLevelChangedEvent(int level) => Level = level;
    }

    /// <summary>战斗伤害结算（可变管线，handler 可修改倍率或取消）。</summary>
    public struct CombatDamageEvent : IEvent
    {
        public readonly int BaseDamage;
        public readonly int TargetId;
        public float Multiplier;
        public bool IsCancelled;

        public CombatDamageEvent(int baseDamage, int targetId)
        {
            BaseDamage = baseDamage;
            TargetId = targetId;
            Multiplier = 1f;
            IsCancelled = false;
        }
    }

    /// <summary>任务完成。</summary>
    public readonly struct QuestCompletedEvent : IEvent
    {
        public readonly int QuestId;
        public QuestCompletedEvent(int questId) => QuestId = questId;
    }
}
