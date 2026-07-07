using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using GameFramework.Events;

namespace GameFramework.Events.EditorTools
{
    /// <summary>事件系统调试面板：通道/handler 检视、收发日志、手动派发。</summary>
    public class EventDebuggerWindow : EditorWindow
    {
        private enum Tab { Channels, Log, Dispatch }

        [MenuItem("Tools/事件系统/事件调试器 _F11")]
        private static void Open()
        {
            var window = GetWindow<EventDebuggerWindow>();
            window.titleContent = new GUIContent("事件调试器");
            window.minSize = new Vector2(420, 300);
        }

        private Tab _tab;
        private Vector2 _scroll;
        private string _search = "";
        private bool _logPaused;

        private Type[] _eventTypes;
        private string[] _eventTypeNames;
        private int _typeIndex;
        private object _dispatchInstance;

        private void OnEnable() => EventBus.DebugLogEnabled = true;
        private void OnDisable() => EventBus.DebugLogEnabled = false;

        private void OnGUI()
        {
            if (EventBus.Instance == null)
            {
                EditorGUILayout.HelpBox("事件总线尚未初始化，请进入 Play Mode。", MessageType.Info);
                return;
            }

            DrawToolbar();
            switch (_tab)
            {
                case Tab.Channels: DrawChannels(); break;
                case Tab.Log: DrawLog(); break;
                case Tab.Dispatch: DrawDispatch(); break;
            }
        }

        private void Update()
        {
            if (EventBus.Instance != null) Repaint();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _tab = (Tab)GUILayout.Toolbar((int)_tab, new[] { "通道", "日志", "手动派发" },
                    EditorStyles.toolbarButton, GUILayout.Width(240));
                GUILayout.FlexibleSpace();
                var stack = EventBus.Instance.DispatchStack;
                var stackText = stack.Count > 0 ? string.Join(" -> ", stack.Select(t => t.Name)) : "空闲";
                GUILayout.Label($"通道: {EventBus.Instance.DebugChannels.Count}   " +
                                 $"递归深度: {EventBus.Instance.GlobalDepth}/{EventBus.MaxDepth}   " +
                                 $"调用栈: {stackText}");
                if (GUILayout.Button("清空所有订阅", EditorStyles.toolbarButton, GUILayout.Width(90)))
                    EventBus.Instance.Clear();
            }
        }

        private void DrawChannels()
        {
            _search = DrawSearchField(_search);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            foreach (var kv in EventBus.Instance.DebugChannels.OrderBy(k => k.Key.Name))
            {
                var typeName = kv.Key.Name;
                if (!Matches(typeName, _search)) continue;

                var channel = kv.Value;
                EditorGUILayout.LabelField(
                    $"{typeName}   (Action:{channel.HandlerCount}  Ref:{channel.RefHandlerCount})",
                    EditorStyles.boldLabel);

                foreach (var info in channel.GetDebugInfo())
                {
                    var flags = (info.IsRef ? "[Ref]" : "") + (info.Once ? "[Once]" : "") + (info.HasFilter ? "[Filter]" : "");
                    EditorGUILayout.LabelField($"    #{info.Id}  优先级={info.Priority}  {flags}  -> {info.Target}");
                }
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
                    EventBus.Instance.DebugLog.Clear();
            }

            if (_logPaused) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var log = EventBus.Instance.DebugLog;
            for (var i = log.Count - 1; i >= 0; i--)
            {
                var e = log[i];
                if (!Matches(e.EventType.Name, _search)) continue;
                EditorGUILayout.LabelField($"{e.Time:HH:mm:ss.fff}  [{e.Action}]  {e.EventType.Name}  {e.Detail}");
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawDispatch()
        {
            EnsureEventTypes();
            if (_eventTypes.Length == 0)
            {
                EditorGUILayout.HelpBox("未找到任何 IEvent 类型。", MessageType.Info);
                return;
            }

            var newIndex = EditorGUILayout.Popup("事件类型", _typeIndex, _eventTypeNames);
            if (newIndex != _typeIndex || _dispatchInstance == null)
            {
                _typeIndex = newIndex;
                _dispatchInstance = Activator.CreateInstance(_eventTypes[_typeIndex]);
            }

            var type = _eventTypes[_typeIndex];
            EditorGUILayout.Space();

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var value = field.GetValue(_dispatchInstance);
                var newValue = DrawField(field.Name, field.FieldType, value);
                if (!Equals(newValue, value))
                    field.SetValue(_dispatchInstance, newValue);
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Send")) Dispatch(type, nameof(EventBus.Send));
                    if (GUILayout.Button("SendRef")) Dispatch(type, nameof(EventBus.SendRef));
                }
            }
        }

        private void EnsureEventTypes()
        {
            if (_eventTypes != null) return;
            _eventTypes = TypeCache.GetTypesDerivedFrom<IEvent>()
                .Where(t => t.IsValueType && !t.IsAbstract)
                .OrderBy(t => t.Name)
                .ToArray();
            _eventTypeNames = _eventTypes.Select(t => t.Name).ToArray();
        }

        private void Dispatch(Type type, string methodName)
        {
            var method = typeof(EventBus).GetMethod(methodName)?.MakeGenericMethod(type);
            var args = new[] { _dispatchInstance };
            method.Invoke(EventBus.Instance, args);
            _dispatchInstance = args[0]; // SendRef 会通过 ref 回写字段
        }

        private static object DrawField(string name, Type fieldType, object value)
        {
            if (fieldType == typeof(int)) return EditorGUILayout.IntField(name, (int)value);
            if (fieldType == typeof(float)) return EditorGUILayout.FloatField(name, (float)value);
            if (fieldType == typeof(bool)) return EditorGUILayout.Toggle(name, (bool)value);
            if (fieldType == typeof(string)) return EditorGUILayout.TextField(name, (string)value ?? "");
            if (fieldType.IsEnum) return EditorGUILayout.EnumPopup(name, (Enum)value);

            EditorGUILayout.LabelField(name, $"不支持编辑的类型: {fieldType.Name}");
            return value;
        }

        private static string DrawSearchField(string search) =>
            EditorGUILayout.TextField("过滤", search);

        private static bool Matches(string name, string search) =>
            string.IsNullOrEmpty(search) || name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
