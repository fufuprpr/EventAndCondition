using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Events;

namespace GameFramework.Conditions
{
    /// <summary>叶子条件基类：声明依赖事件。</summary>
    public abstract class LeafCondition : Condition
    {
        protected abstract Type WatchEvent { get; }

        internal override void CollectEvents(HashSet<Type> deps) => deps.Add(WatchEvent);
    }

    public sealed class PlayerLevelReachedCondition : LeafCondition
    {
        private int _min;

        protected override Type WatchEvent => typeof(PlayerLevelChangedEvent);

        public override void Configure(IConditionParams p) => _min = p.GetInt("min");
        public override bool Evaluate() => GameQuery.PlayerLevel >= _min;

#if UNITY_EDITOR
        internal override string DebugDescribe() => $"PlayerLevelReached(min={_min})";
#endif
    }

    public sealed class CombatDamageLandedCondition : LeafCondition
    {
        protected override Type WatchEvent => typeof(CombatDamageEvent);
        public override bool Evaluate() => GameQuery.LastCombatDamageLanded;

#if UNITY_EDITOR
        internal override string DebugDescribe() => "CombatDamageLanded";
#endif
    }

    public sealed class QuestCompletedCondition : LeafCondition
    {
        private int _questId;

        protected override Type WatchEvent => typeof(QuestCompletedEvent);

        public override void Configure(IConditionParams p) => _questId = p.GetInt("questId");
        public override bool Evaluate() => GameQuery.IsQuestCompleted(_questId);

#if UNITY_EDITOR
        internal override string DebugDescribe() => $"QuestCompleted(questId={_questId})";
#endif
    }
}
