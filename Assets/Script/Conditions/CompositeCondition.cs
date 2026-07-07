using System;
using System.Collections.Generic;

namespace GameFramework.Conditions
{
    /// <summary>组合节点基类。</summary>
    public abstract class CompositeCondition : Condition
    {
        protected readonly Condition[] Children;

        protected CompositeCondition(params Condition[] children) => Children = children;

        internal override void CollectEvents(HashSet<Type> deps)
        {
            foreach (var child in Children)
                child.CollectEvents(deps);
        }
    }

    /// <summary>全部子节点满足时成立。</summary>
    public sealed class AndCondition : CompositeCondition
    {
        public AndCondition(params Condition[] children) : base(children) { }

        public override bool Evaluate()
        {
            foreach (var child in Children)
                if (!child.Evaluate()) return false;
            return true;
        }

#if UNITY_EDITOR
        internal override string DebugDescribe()
        {
            var parts = new string[Children.Length];
            for (var i = 0; i < Children.Length; i++)
                parts[i] = Children[i].DebugDescribe();
            return $"AND({string.Join(", ", parts)})";
        }
#endif
    }

    /// <summary>任一子节点满足时成立。</summary>
    public sealed class OrCondition : CompositeCondition
    {
        public OrCondition(params Condition[] children) : base(children) { }

        public override bool Evaluate()
        {
            foreach (var child in Children)
                if (child.Evaluate()) return true;
            return false;
        }

#if UNITY_EDITOR
        internal override string DebugDescribe()
        {
            var parts = new string[Children.Length];
            for (var i = 0; i < Children.Length; i++)
                parts[i] = Children[i].DebugDescribe();
            return $"OR({string.Join(", ", parts)})";
        }
#endif
    }

    /// <summary>对单个子节点取反。</summary>
    public sealed class NotCondition : CompositeCondition
    {
        public NotCondition(Condition inner) : base(inner) { }

        public override bool Evaluate() => !Children[0].Evaluate();

#if UNITY_EDITOR
        internal override string DebugDescribe() => $"NOT({Children[0].DebugDescribe()})";
#endif
    }
}
