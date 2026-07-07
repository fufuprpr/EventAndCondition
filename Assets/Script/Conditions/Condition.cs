using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace GameFramework.Conditions
{
    /// <summary>
    /// 条件图节点基类。无节点缓存，由 Trigger 在相关事件派发后全量 Evaluate。
    /// </summary>
    public abstract class Condition
    {
        /// <summary>读取当前状态快照，返回是否满足。</summary>
        public abstract bool Evaluate();

        /// <summary>收集本节点依赖的事件类型，供 ConditionManager 建立索引。</summary>
        internal abstract void CollectEvents(HashSet<Type> deps);

        /// <summary>表驱动参数注入，代码构建时可不实现。</summary>
        public virtual void Configure(IConditionParams p) { }

#if UNITY_EDITOR
        internal virtual string DebugDescribe() => GetType().Name;
#endif

        // ---- 静态工厂 ----

        /// <summary>自定义 check，无参数。watchEvents 声明依赖事件，派发后触发重算。</summary>
        public static Condition From(Expression<Func<bool>> check, params Type[] watchEvents)
        {
            var compiled = check.Compile();
            return new FuncCondition(_ => compiled(), watchEvents, check.Body.ToString());
        }

        /// <summary>自定义 check，可读参数。</summary>
        public static Condition From(Expression<Func<IConditionParams, bool>> check, params Type[] watchEvents)
        {
            var compiled = check.Compile();
            return new FuncCondition(compiled, watchEvents, check.Body.ToString());
        }

        /// <summary>自定义 check + 参数。</summary>
        public static Condition From(Expression<Func<IConditionParams, bool>> check, Type[] watchEvents,
            params (string key, object value)[] parameters)
        {
            var condition = new FuncCondition(check.Compile(), watchEvents, check.Body.ToString());
            if (parameters is { Length: > 0 })
            {
                var dict = new Dictionary<string, object>(parameters.Length);
                foreach (var (key, value) in parameters)
                    dict[key] = value;
                condition.Configure(new ConditionParams(dict));
            }
            return condition;
        }

        /// <summary>按枚举从注册表创建语义条件。参数支持 string / int / bool 等，内部统一规范化。</summary>
        public static Condition Of(ConditionType type, params (string key, object value)[] parameters)
        {
            var condition = ConditionRegistry.Create(type);
            if (parameters is { Length: > 0 })
            {
                var dict = new Dictionary<string, object>(parameters.Length);
                foreach (var (key, value) in parameters)
                    dict[key] = value;
                condition.Configure(new ConditionParams(dict));
            }
            return condition;
        }

        /// <summary>全部满足（AND）。</summary>
        public static Condition All(params Condition[] children) => new AndCondition(children);

        /// <summary>任一满足（OR）。</summary>
        public static Condition Any(params Condition[] children) => new OrCondition(children);

        /// <summary>取反（NOT）。</summary>
        public static Condition Not(Condition inner) => new NotCondition(inner);

        // ---- 实例 Fluent ----

        public Condition And(Condition other) => new AndCondition(this, other);
        public Condition Or(Condition other) => new OrCondition(this, other);
    }
}
