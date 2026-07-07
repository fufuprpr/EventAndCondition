using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.Conditions
{
    /// <summary>
    /// 表驱动入口：载入条件配置，按 name 绑定回调并注册到 ConditionManager。
    /// 结构与触发配置来自表，回调由代码提供。
    /// </summary>
    public sealed class ConditionTable
    {
        private readonly Dictionary<string, ConditionDef> _defs = new();
        private readonly Dictionary<string, int> _bound = new();

        public void Load(string json)
        {
            var table = ConditionParser.ParseTable(json);
            foreach (var def in table.Conditions)
                _defs[def.Name] = def;
        }

        public void LoadResource(string resPath)
        {
            var asset = Resources.Load<TextAsset>(resPath);
            if (asset == null)
                throw new InvalidOperationException($"未找到条件配置: Resources/{resPath}");
            Load(asset.text);
        }

        /// <summary>构建条件树并注册回调，返回 ConditionManager 分配的 id。</summary>
        public int Bind(string name, ConditionReaction reaction, object userData = null)
        {
            if (_bound.TryGetValue(name, out var oldId))
            {
                ConditionManager.Instance.Unregister(oldId);
                _bound.Remove(name);
            }

            var def = _defs[name];
            var tree = ConditionParser.ParseNode(def.Root);
            var mode = Enum.Parse<TriggerMode>(def.Mode);
            var id = ConditionManager.Instance.Register(tree, reaction, mode, def.Once, userData);
            _bound[name] = id;
            return id;
        }

        public void Unbind(string name)
        {
            if (!_bound.TryGetValue(name, out var id)) return;
            _bound.Remove(name);
            ConditionManager.Instance.Unregister(id);
        }

        /// <summary>条件的描述本地化 key，供 UI 显示需求文案。</summary>
        public string GetDesc(string name) => _defs[name].Desc;
    }
}
