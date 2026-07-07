using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using GameFramework;
using GameFramework.Conditions;

namespace GameFramework.Conditions.EditorTools
{
    /// <summary>条件系统调试面板：Trigger 检视、条件树添加、重算日志、GameQuery 编辑。</summary>
    public class ConditionDebuggerWindow : EditorWindow
    {
        private enum Tab { Triggers, Add, Index, Log, State }

        [MenuItem("Tools/事件系统/条件调试器 _F12")]
        private static void Open()
        {
            var window = GetWindow<ConditionDebuggerWindow>();
            window.titleContent = new GUIContent("条件调试器");
            window.minSize = new Vector2(480, 360);
        }

        private Tab _tab;
        private Vector2 _scrollTriggers;
        private Vector2 _scrollAdd;
        private Vector2 _scrollIndex;
        private Vector2 _scrollLog;
        private Vector2 _scrollState;
        private string _search = "";
        private bool _logPaused;

        private ConditionType[] _leafTypes;
        private string[] _leafTypeNames;
        private readonly ConditionTreeNode _treeRoot = ConditionTreeNode.CreateDefault();
        private TriggerMode _mode = TriggerMode.RisingEdge;
        private bool _once;
        private string _userData = "";

        private readonly List<ConditionManager.TriggerDebugInfo> _triggerBuffer = new();
        private readonly List<(Type eventType, int count, string triggerIds)> _indexBuffer = new();
        private readonly List<(int id, bool satisfied, string describe)> _liveBuffer = new();

        private void OnEnable() => ConditionManager.DebugLogEnabled = true;
        private void OnDisable() => ConditionManager.DebugLogEnabled = false;

        private void OnGUI()
        {
            if (ConditionManager.Instance == null)
            {
                EditorGUILayout.HelpBox("条件系统尚未初始化，请进入 Play Mode。", MessageType.Info);
                return;
            }

            DrawToolbar();
            switch (_tab)
            {
                case Tab.Triggers: DrawTriggers(); break;
                case Tab.Add: DrawAdd(); break;
                case Tab.Index: DrawIndex(); break;
                case Tab.Log: DrawLog(); break;
                case Tab.State: DrawQueryState(); break;
            }
        }

        private void Update()
        {
            if (ConditionManager.Instance != null) Repaint();
        }

        private void DrawToolbar()
        {
            var mgr = ConditionManager.Instance;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _tab = (Tab)GUILayout.Toolbar((int)_tab, new[] { "触发器", "添加", "索引", "日志", "状态" },
                    EditorStyles.toolbarButton, GUILayout.Width(300));
                GUILayout.FlexibleSpace();
                GUILayout.Label($"触发器: {mgr.DebugTriggerCount}   索引: {mgr.DebugIndexCount}");
                if (GUILayout.Button("清空", EditorStyles.toolbarButton, GUILayout.Width(50)))
                    mgr.Clear();
            }
        }

        private void DrawTriggers()
        {
            _search = DrawSearchField(_search);
            ConditionManager.Instance.FillTriggerDebugInfos(_triggerBuffer);

            int? unregisterId = null;
            _scrollTriggers = EditorGUILayout.BeginScrollView(_scrollTriggers);
            foreach (var info in _triggerBuffer.OrderBy(t => t.Id))
            {
                if (!Matches(info.Id.ToString(), _search) &&
                    !Matches(info.Root, _search) &&
                    !Matches(info.WatchEvents, _search)) continue;

                using (new EditorGUILayout.HorizontalScope())
                {
                    var satisfied = info.Satisfied ? "满足" : "不满足";
                    var once = info.Once ? " [Once]" : "";
                    EditorGUILayout.LabelField($"#{info.Id}  {satisfied}  [{info.Mode}]{once}",
                        EditorStyles.boldLabel, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("注销", GUILayout.Width(50)))
                        unregisterId = info.Id;
                }
                EditorGUILayout.LabelField($"    条件: {info.Root}");
                EditorGUILayout.LabelField($"    监听: {info.WatchEvents}");
                if (!string.IsNullOrEmpty(info.UserData))
                    EditorGUILayout.LabelField($"    UserData: {info.UserData}");
                EditorGUILayout.Space(4);
            }
            EditorGUILayout.EndScrollView();

            if (unregisterId.HasValue)
                ConditionManager.Instance.Unregister(unregisterId.Value);
        }

        private void DrawAdd()
        {
            EnsureLeafTypes();

            EditorGUILayout.LabelField("新建条件", EditorStyles.boldLabel);
            DrawPresets();
            EditorGUILayout.Space(4);

            _scrollAdd = EditorGUILayout.BeginScrollView(_scrollAdd);
            ConditionTreeEditor.Draw(_treeRoot, _leafTypes, _leafTypeNames);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(4);
            _mode = (TriggerMode)EditorGUILayout.EnumPopup("触发模式", _mode);
            _once = EditorGUILayout.Toggle("Once", _once);
            _userData = EditorGUILayout.TextField("UserData", _userData);

            var preview = ConditionTreeEditor.Build(_treeRoot);
            EditorGUILayout.LabelField("预览", ConditionManager.Instance.DescribeCondition(preview));

            if (GUILayout.Button("注册"))
            {
                var userData = string.IsNullOrEmpty(_userData) ? null : (object)_userData;
                var id = ConditionManager.Instance.Register(preview, OnDebugReaction, _mode, _once, userData);
                Debug.Log($"[Condition调试] 已注册 #{id}: {ConditionManager.Instance.DescribeCondition(preview)}");
            }
        }

        private void DrawPresets()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("单叶子"))
                    LoadPresetLeaf();
                if (GUILayout.Button("AND"))
                    LoadPresetAnd();
                if (GUILayout.Button("OR嵌套"))
                    LoadPresetOrNested();
                if (GUILayout.Button("NOT"))
                    LoadPresetNot();
            }
        }

        private void LoadPresetLeaf() => SetLeaf(_treeRoot, ConditionType.PlayerLevelReached, ("min", "3"));

        private void LoadPresetAnd()
        {
            _treeRoot.SetKind(TreeNodeKind.And);
            SetLeaf(_treeRoot.Children[0], ConditionType.PlayerLevelReached, ("min", "2"));
            SetLeaf(_treeRoot.Children[1], ConditionType.CombatDamageLanded);
        }

        private void LoadPresetOrNested()
        {
            _treeRoot.SetKind(TreeNodeKind.Or);
            SetLeaf(_treeRoot.Children[0], ConditionType.PlayerLevelReached, ("min", "10"));
            _treeRoot.Children[1].SetKind(TreeNodeKind.And);
            SetLeaf(_treeRoot.Children[1].Children[0], ConditionType.PlayerLevelReached, ("min", "2"));
            SetLeaf(_treeRoot.Children[1].Children[1], ConditionType.CombatDamageLanded);
        }

        private void LoadPresetNot()
        {
            _treeRoot.SetKind(TreeNodeKind.Not);
            SetLeaf(_treeRoot.Children[0], ConditionType.CombatDamageLanded);
        }

        private static void SetLeaf(ConditionTreeNode node, ConditionType type, params (string key, string value)[] overrides)
        {
            node.SetKind(TreeNodeKind.Leaf);
            node.SetLeafType(type);
            foreach (var (key, value) in overrides)
                node.Params[key] = value;
        }

        private static void OnDebugReaction(in ConditionArgs args)
        {
            Debug.Log($"[Condition调试] 触发 id={args.Id} satisfied={args.IsSatisfied} userData={args.UserData}");
        }

        private void EnsureLeafTypes()
        {
            if (_leafTypes != null) return;
            _leafTypes = Enum.GetValues(typeof(ConditionType))
                .Cast<ConditionType>()
                .Where(t => t > ConditionType.None && t < ConditionType.Max)
                .ToArray();
            _leafTypeNames = _leafTypes.Select(t => t.ToString()).ToArray();
        }

        private void DrawIndex()
        {
            _search = DrawSearchField(_search);
            ConditionManager.Instance.FillIndexDebugInfos(_indexBuffer);

            _scrollIndex = EditorGUILayout.BeginScrollView(_scrollIndex);
            foreach (var (eventType, count, triggerIds) in _indexBuffer)
            {
                if (!Matches(eventType.Name, _search)) continue;

                EditorGUILayout.LabelField($"{eventType.Name}   ({count})", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"    {triggerIds}");
                EditorGUILayout.Space(4);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawLog()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _search = DrawSearchField(_search);
                _logPaused = GUILayout.Toggle(_logPaused, "暂停", EditorStyles.toolbarButton, GUILayout.Width(50));
                if (GUILayout.Button("清空", GUILayout.Width(50)))
                    ConditionManager.Instance.DebugLog.Clear();
            }

            if (_logPaused) return;

            _scrollLog = EditorGUILayout.BeginScrollView(_scrollLog);
            var log = ConditionManager.Instance.DebugLog;
            for (var i = log.Count - 1; i >= 0; i--)
            {
                var e = log[i];
                var eventName = e.EventType?.Name ?? "-";
                if (!Matches(eventName, _search) && !Matches(e.TriggerId.ToString(), _search) &&
                    !Matches(e.Detail, _search)) continue;

                var fired = e.Fired ? " 触发" : "";
                var satisfied = e.Satisfied ? "满足" : "不满足";
                EditorGUILayout.LabelField(
                    $"{e.Time:HH:mm:ss.fff}  [{e.Action}]  #{e.TriggerId}  {eventName}  {satisfied}{fired}  {e.Detail}");
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawQueryState()
        {
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                EditorGUILayout.LabelField("GameQuery（条件 Evaluate 读取）", EditorStyles.boldLabel);
                GameQuery.PlayerLevel = EditorGUILayout.IntField("PlayerLevel", GameQuery.PlayerLevel);
                GameQuery.LastCombatDamageLanded =
                    EditorGUILayout.Toggle("LastCombatDamageLanded", GameQuery.LastCombatDamageLanded);

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("当前快照求值", EditorStyles.boldLabel);
                ConditionManager.Instance.FillLiveEvaluations(_liveBuffer);

                _scrollState = EditorGUILayout.BeginScrollView(_scrollState);
                foreach (var (id, satisfied, describe) in _liveBuffer.OrderBy(e => e.id))
                {
                    var mark = satisfied ? "✓" : "✗";
                    EditorGUILayout.LabelField($"#{id}  {mark}  {describe}");
                }
                EditorGUILayout.EndScrollView();
            }

            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("进入 Play Mode 后可编辑 GameQuery 并预览求值。", MessageType.Info);
        }

        private static string DrawSearchField(string search) =>
            EditorGUILayout.TextField("过滤", search);

        private static bool Matches(string text, string search) =>
            string.IsNullOrEmpty(search) ||
            (text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
