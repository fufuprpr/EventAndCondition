using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using UnityEngine;

namespace GameFramework.Conditions
{
    internal sealed class FuncCondition : Condition
    {
        private static readonly IConditionParams Empty = new ConditionParams((Dictionary<string, string>)null);

        private readonly Func<IConditionParams, bool> _check;
        private readonly Type[] _watchEvents;
        private readonly string _exprBody;
        private IConditionParams _params = Empty;

        public FuncCondition(Func<IConditionParams, bool> check, Type[] watchEvents, string exprBody = null)
        {
            _check = check;
            _watchEvents = watchEvents ?? Array.Empty<Type>();
            _exprBody = exprBody;
            if (_watchEvents.Length == 0)
                Debug.LogWarning("FuncCondition 未声明 watchEvents，单独注册时不会被事件驱动重算。");
        }

        public override void Configure(IConditionParams p) => _params = p ?? Empty;

        public override bool Evaluate() => _check(_params);

        internal override void CollectEvents(HashSet<Type> deps)
        {
            foreach (var t in _watchEvents)
                deps.Add(t);
        }

#if UNITY_EDITOR
        internal override string DebugDescribe()
        {
            var sb = new StringBuilder();
            sb.Append(string.IsNullOrEmpty(_exprBody) ? "Func" : FormatExprBody(_exprBody));

            var paramText = _params is ConditionParams cp ? cp.DebugFormat() : "";
            if (!string.IsNullOrEmpty(paramText))
            {
                sb.Append(" [");
                sb.Append(paramText);
                sb.Append(']');
            }

            sb.Append(" @ ");
            if (_watchEvents.Length == 0)
                sb.Append("(无监听事件)");
            else
            {
                for (var i = 0; i < _watchEvents.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(_watchEvents[i].Name);
                }
            }

            return sb.ToString();
        }

        private static string FormatExprBody(string body)
        {
            body = body.Trim();
            if (body.Length >= 2 && body[0] == '(' && body[^1] == ')')
                body = body.Substring(1, body.Length - 2).Trim();
            return body;
        }
#endif
    }
}
