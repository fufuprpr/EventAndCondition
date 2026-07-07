using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameFramework.Conditions
{
    /// <summary>参数值统一规范化为字符串；读取与 UI 控件类型推断。</summary>
    public static class ConditionParamCoercion
    {
        public enum ValueKind { Bool, Int, Float, String }

        public static Dictionary<string, string> ToStringDict(Dictionary<string, object> src)
        {
            if (src == null || src.Count == 0) return new Dictionary<string, string>();
            var dict = new Dictionary<string, string>(src.Count);
            foreach (var (key, value) in src)
                dict[key] = ToString(value);
            return dict;
        }

        public static string ToString(object value) => value switch
        {
            null => "",
            bool b => b.ToString().ToLowerInvariant(),
            string s => s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };

        /// <summary>根据默认值推断 UI 控件类型（比根据当前编辑值推断更稳定）。</summary>
        public static ValueKind InferKind(string text)
        {
            if (string.IsNullOrEmpty(text)) return ValueKind.String;
            if (bool.TryParse(text, out _)) return ValueKind.Bool;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
                && !text.Contains("."))
                return ValueKind.Int;
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                return ValueKind.Float;
            return ValueKind.String;
        }
    }
}
