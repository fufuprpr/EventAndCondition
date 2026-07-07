using System;
using System.Collections.Generic;

namespace GameFramework.Conditions
{
    /// <summary>ConditionType 到条件工厂的映射。</summary>
    public static class ConditionRegistry
    {
        private static readonly Func<Condition>[] Factories = new Func<Condition>[(int)ConditionType.Max];

        public static void Register(ConditionType type, Func<Condition> factory)
            => Factories[(int)type] = factory;

        public static Condition Create(ConditionType type)
        {
            var factory = Factories[(int)type];
            if (factory == null)
                throw new ArgumentException($"未注册的条件类型: {type}");
            return factory();
        }

        public static Condition CreateConfigured(ConditionType type, Dictionary<string, string> values)
        {
            var condition = Create(type);
            if (values is { Count: > 0 })
                condition.Configure(new ConditionParams(values));
            return condition;
        }
    }
}
