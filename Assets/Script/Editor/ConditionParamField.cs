using System.Globalization;
using UnityEditor;
using GameFramework.Conditions;

namespace GameFramework.Conditions.EditorTools
{
    /// <summary>按当前字符串内容推断控件类型。</summary>
    internal static class ConditionParamField
    {
        public static string Draw(string label, string value)
        {
            return ConditionParamCoercion.InferKind(value) switch
            {
                ConditionParamCoercion.ValueKind.Bool =>
                    EditorGUILayout.Toggle(label, bool.TryParse(value, out var b) && b)
                        .ToString().ToLowerInvariant(),
                ConditionParamCoercion.ValueKind.Int =>
                    EditorGUILayout.IntField(label,
                            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : 0)
                        .ToString(CultureInfo.InvariantCulture),
                ConditionParamCoercion.ValueKind.Float =>
                    EditorGUILayout.FloatField(label,
                            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f)
                        .ToString(CultureInfo.InvariantCulture),
                _ => EditorGUILayout.TextField(label, value ?? "")
            };
        }
    }
}
