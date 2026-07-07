namespace GameFramework.Conditions
{
    /// <summary>条件类型主键。新条件插在 None 与 Max 之间。</summary>
    public enum ConditionType
    {
        None = 0,
        PlayerLevelReached,
        CombatDamageLanded,
        QuestCompleted,
        Max,
    }
}
