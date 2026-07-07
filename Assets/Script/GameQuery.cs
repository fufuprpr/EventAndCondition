using System.Collections.Generic;

namespace GameFramework
{
    /// <summary>条件系统可读的游戏状态快照，由业务 handler 写入。</summary>
    public static class GameQuery
    {
        public static int PlayerLevel;
        public static bool LastCombatDamageLanded;

        private static readonly HashSet<int> CompletedQuestIds = new();

        public static bool IsQuestCompleted(int questId) => CompletedQuestIds.Contains(questId);

        public static void SetQuestCompleted(int questId) => CompletedQuestIds.Add(questId);

        public static void ClearQuests() => CompletedQuestIds.Clear();
    }
}
