namespace GameFramework.Conditions
{
    public static class ConditionSchema
    {
        public static void RegisterAll()
        {
            ConditionRegistry.Register(ConditionType.PlayerLevelReached, () => new PlayerLevelReachedCondition());
            ConditionRegistry.Register(ConditionType.CombatDamageLanded, () => new CombatDamageLandedCondition());
            ConditionRegistry.Register(ConditionType.QuestCompleted, () => new QuestCompletedCondition());
        }
    }
}
