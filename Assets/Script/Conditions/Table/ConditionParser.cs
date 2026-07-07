using System;
using Newtonsoft.Json;

namespace GameFramework.Conditions
{
    /// <summary>将 DTO 递归翻译为运行时 Condition 树。</summary>
    public static class ConditionParser
    {
        public static ConditionTableDef ParseTable(string json)
            => JsonConvert.DeserializeObject<ConditionTableDef>(json);

        public static Condition ParseNode(ConditionNodeDef node)
        {
            if (!string.IsNullOrEmpty(node.Op))
                return ParseComposite(node);

            var type = Enum.Parse<ConditionType>(node.Type);
            var condition = ConditionRegistry.Create(type);
            condition.Configure(new ConditionParams(node.Params));
            return condition;
        }

        private static Condition ParseComposite(ConditionNodeDef node)
        {
            switch (node.Op.ToLowerInvariant())
            {
                case "and": return Condition.All(ParseChildren(node));
                case "or": return Condition.Any(ParseChildren(node));
                case "not":
                    if (node.Children == null || node.Children.Length == 0)
                        throw new ArgumentException("NOT 节点缺少 children");
                    return Condition.Not(ParseNode(node.Children[0]));
                default: throw new ArgumentException($"未知组合算子: {node.Op}");
            }
        }

        private static Condition[] ParseChildren(ConditionNodeDef node)
        {
            if (node.Children == null || node.Children.Length == 0)
                throw new ArgumentException($"{node.Op} 节点缺少 children");
            var children = new Condition[node.Children.Length];
            for (var i = 0; i < children.Length; i++)
                children[i] = ParseNode(node.Children[i]);
            return children;
        }
    }
}
