using System.Collections.Generic;
using Newtonsoft.Json;

namespace GameFramework.Conditions
{
    /// <summary>条件节点 DTO。op 有值=组合节点，type 有值=叶子节点。</summary>
    public sealed class ConditionNodeDef
    {
        [JsonProperty("op")] public string Op;
        [JsonProperty("type")] public string Type;
        [JsonProperty("params")] public Dictionary<string, object> Params;
        [JsonProperty("children")] public ConditionNodeDef[] Children;
    }

    /// <summary>单条条件定义。</summary>
    public sealed class ConditionDef
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("mode")] public string Mode;
        [JsonProperty("once")] public bool Once;
        [JsonProperty("desc")] public string Desc;
        [JsonProperty("root")] public ConditionNodeDef Root;
    }

    /// <summary>整张条件表。</summary>
    public sealed class ConditionTableDef
    {
        [JsonProperty("conditions")] public ConditionDef[] Conditions;
    }
}
