using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using GameFramework.Conditions;

namespace GameFramework.Conditions.EditorTools
{
    internal enum TreeNodeKind { Leaf, And, Or, Not }

    internal sealed class ConditionTreeNode
    {
        public TreeNodeKind Kind = TreeNodeKind.Leaf;
        public ConditionType LeafType = ConditionType.PlayerLevelReached;
        public readonly Dictionary<string, string> Params = new();
        public readonly List<ConditionTreeNode> Children = new();

        public static ConditionTreeNode CreateDefault() => new();

        public void SetKind(TreeNodeKind newKind)
        {
            if (Kind == newKind) return;
            Kind = newKind;
            Children.Clear();
            switch (newKind)
            {
                case TreeNodeKind.And:
                case TreeNodeKind.Or:
                    Children.Add(CreateDefault());
                    Children.Add(CreateDefault());
                    break;
                case TreeNodeKind.Not:
                    Children.Add(CreateDefault());
                    break;
            }
        }

        public void SetLeafType(ConditionType type)
        {
            if (LeafType == type) return;
            LeafType = type;
            Params.Clear();
        }
    }

    /// <summary>调试面板用条件树编辑器，支持 AND/OR/NOT 嵌套。</summary>
    internal static class ConditionTreeEditor
    {
        private static readonly string[] KindNames = { "叶子", "AND", "OR", "NOT" };

        public static void Draw(ConditionTreeNode root, ConditionType[] leafTypes, string[] leafTypeNames)
        {
            EditorGUILayout.LabelField("条件树", EditorStyles.boldLabel);
            DrawNode(root, leafTypes, leafTypeNames, 0, null, -1);
        }

        public static Condition Build(ConditionTreeNode node)
        {
            switch (node.Kind)
            {
                case TreeNodeKind.Leaf:
                    return CreateLeaf(node.LeafType, node.Params);
                case TreeNodeKind.And:
                    return Condition.All(node.Children.Select(Build).ToArray());
                case TreeNodeKind.Or:
                    return Condition.Any(node.Children.Select(Build).ToArray());
                case TreeNodeKind.Not:
                    return Condition.Not(Build(node.Children[0]));
                default:
                    return CreateLeaf(ConditionType.PlayerLevelReached, new Dictionary<string, string> { ["min"] = "1" });
            }
        }

        private static void DrawNode(ConditionTreeNode node, ConditionType[] leafTypes, string[] leafTypeNames,
            int depth, List<ConditionTreeNode> parentList, int indexInParent)
        {
            EditorGUI.indentLevel = depth;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawNodeHeader(node, leafTypes, leafTypeNames, parentList, indexInParent);

                if (node.Kind is TreeNodeKind.And or TreeNodeKind.Or)
                    DrawCompositeChildren(node, leafTypes, leafTypeNames, depth);
                else if (node.Kind == TreeNodeKind.Not)
                    DrawNotChild(node, leafTypes, leafTypeNames, depth);
            }
            EditorGUI.indentLevel = 0;
        }

        private static void DrawNodeHeader(ConditionTreeNode node, ConditionType[] leafTypes, string[] leafTypeNames,
            List<ConditionTreeNode> parentList, int indexInParent)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var kindIndex = (int)node.Kind;
                var newKindIndex = EditorGUILayout.Popup(kindIndex, KindNames, GUILayout.Width(80));
                if (newKindIndex != kindIndex)
                    node.SetKind((TreeNodeKind)newKindIndex);

                if (node.Kind == TreeNodeKind.Leaf)
                {
                    var typeIndex = System.Array.IndexOf(leafTypes, node.LeafType);
                    if (typeIndex < 0) typeIndex = 0;
                    var newTypeIndex = EditorGUILayout.Popup(typeIndex, leafTypeNames);
                    if (newTypeIndex != typeIndex)
                        node.SetLeafType(leafTypes[newTypeIndex]);
                }

                GUILayout.FlexibleSpace();
                if (parentList != null && CanRemoveChild(parentList))
                {
                    if (GUILayout.Button("删除", GUILayout.Width(44)))
                        parentList.RemoveAt(indexInParent);
                }
            }

            if (node.Kind == TreeNodeKind.Leaf)
                DrawLeafParams(node);
        }

        private static void DrawLeafParams(ConditionTreeNode node)
        {
            var keys = node.Params.Keys.ToList();
            foreach (var key in keys)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var newKey = EditorGUILayout.TextField(key, GUILayout.Width(100));
                    node.Params[key] = ConditionParamField.Draw("", node.Params[key]);

                    if (GUILayout.Button("-", GUILayout.Width(22)))
                    {
                        node.Params.Remove(key);
                        continue;
                    }

                    if (newKey != key && !string.IsNullOrEmpty(newKey) && !node.Params.ContainsKey(newKey))
                    {
                        var val = node.Params[key];
                        node.Params.Remove(key);
                        node.Params[newKey] = val;
                    }
                }
            }

            if (GUILayout.Button("+ 参数"))
                node.Params["key"] = "";
        }

        private static bool CanRemoveChild(List<ConditionTreeNode> parentList) => parentList.Count > 2;

        private static void DrawCompositeChildren(ConditionTreeNode node, ConditionType[] leafTypes, string[] leafTypeNames, int depth)
        {
            for (var i = 0; i < node.Children.Count; i++)
            {
                var countBefore = node.Children.Count;
                DrawNode(node.Children[i], leafTypes, leafTypeNames, depth + 1, node.Children, i);
                if (node.Children.Count < countBefore)
                    break;
            }

            if (GUILayout.Button("+ 添加子条件"))
                node.Children.Add(ConditionTreeNode.CreateDefault());
        }

        private static void DrawNotChild(ConditionTreeNode node, ConditionType[] leafTypes, string[] leafTypeNames, int depth)
        {
            if (node.Children.Count == 0)
                node.Children.Add(ConditionTreeNode.CreateDefault());
            DrawNode(node.Children[0], leafTypes, leafTypeNames, depth + 1, null, -1);
        }

        private static Condition CreateLeaf(ConditionType type, Dictionary<string, string> paramValues)
            => ConditionRegistry.CreateConfigured(type, paramValues);
    }
}
