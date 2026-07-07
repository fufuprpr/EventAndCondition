using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameFramework.Conditions
{
    /// <summary>参数包：内部一律存字符串，读取时按类型解析。</summary>
    public sealed class ConditionParams : IConditionParams
    {
        private static readonly Dictionary<string, string> Empty = new();

        private readonly Dictionary<string, string> _values;

        public ConditionParams(Dictionary<string, string> values)
            => _values = values ?? Empty;

        public ConditionParams(Dictionary<string, object> values)
            => _values = ConditionParamCoercion.ToStringDict(values);

        public int GetInt(string key) => int.Parse(_values[key], CultureInfo.InvariantCulture);
        public float GetFloat(string key) => float.Parse(_values[key], CultureInfo.InvariantCulture);
        public bool GetBool(string key) => bool.Parse(_values[key]);
        public string GetString(string key) => _values[key];

#if UNITY_EDITOR
        internal string DebugFormat()
        {
            if (_values.Count == 0) return "";
            var sb = new StringBuilder();
            var first = true;
            foreach (var (key, value) in _values)
            {
                if (!first) sb.Append(", ");
                sb.Append(key).Append('=').Append(value);
                first = false;
            }
            return sb.ToString();
        }
#endif
    }
}
