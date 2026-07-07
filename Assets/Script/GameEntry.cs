using GameFramework;
using GameFramework.Conditions;
using GameFramework.Events;
using UnityEngine;

/// <summary>框架入口：初始化事件总线与条件系统。</summary>
public class GameEntry : MonoBehaviour
{
    private void Awake()
    {
        EventBus.Init();
        ConditionManager.Init(EventBus.Instance);
        ConditionSchema.RegisterAll();
        GameQueryBridge.Register(EventBus.Instance);

#if UNITY_EDITOR
        ConditionExamples.Run();
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        ConditionExamples.Shutdown();
#endif
        if (EventBus.Instance != null)
            GameQueryBridge.Unregister(EventBus.Instance);
    }
}
