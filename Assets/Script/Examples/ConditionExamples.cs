using System;
using GameFramework;
using GameFramework.Conditions;
using GameFramework.Events;
using UnityEngine;

/// <summary>
/// 条件系统用法示例。在 GameEntry.Awake 完成初始化后调用 <see cref="Run"/>。
/// </summary>
public static class ConditionExamples
{
    private static int _fromSimpleId;
    private static int _fromParamsId;
    private static int _compositeId;
    private static ConditionTable _table;

    public static void Run()
    {
        ExampleFromSimple();
        ExampleFromWithParams();
        ExampleFromComposite();
        ExampleFromTable();
    }

    public static void Shutdown()
    {
        ConditionManager.Instance.Unregister(_fromSimpleId);
        ConditionManager.Instance.Unregister(_fromParamsId);
        ConditionManager.Instance.Unregister(_compositeId);
        _table?.Unbind("unlockHardMode");
    }

    // ---- Condition.From：无参数 ----

    static void ExampleFromSimple()
    {
        var cond = Condition.From(
            () => GameQuery.LastCombatDamageLanded,
            typeof(CombatDamageEvent));

        _fromSimpleId = ConditionManager.Instance.Register(
            cond,
            OnCombatHit,
            TriggerMode.RisingEdge,
            once: false,
            userData: "combat_hit");
    }

    static void OnCombatHit(in ConditionArgs args)
    {
        Debug.Log($"[Example] 战斗命中条件触发 id={args.Id} tag={args.UserData}");
    }

    // ---- Condition.From：check + 参数 ----

    static void ExampleFromWithParams()
    {
        var cond = Condition.From(
            p => GameQuery.PlayerLevel >= p.GetInt("min"),
            new[] { typeof(PlayerLevelChangedEvent) },
            ("min", 5));

        _fromParamsId = ConditionManager.Instance.Register(
            cond,
            OnLevelReached,
            TriggerMode.RisingEdge);
    }

    static void OnLevelReached(in ConditionArgs args)
    {
        Debug.Log($"[Example] 等级达到条件触发 satisfied={args.IsSatisfied}");
    }

    // ---- Condition.From 与内置条件组合 ----

    static void ExampleFromComposite()
    {
        var cond = Condition.All(
            Condition.From(
                p => GameQuery.PlayerLevel >= p.GetInt("min"),
                new[] { typeof(PlayerLevelChangedEvent) },
                ("min", 3)),
            Condition.Of(ConditionType.CombatDamageLanded));

        _compositeId = ConditionManager.Instance.Register(
            cond,
            (in ConditionArgs args) => Debug.Log("[Example] 升级且命中，组合条件触发"));
    }

    // ---- 表驱动 + 代码回调（JSON 配条件，Bind 绑 callback）----

    static void ExampleFromTable()
    {
        _table = new ConditionTable();
        _table.LoadResource("conditions");

        _table.Bind("unlockHardMode", OnUnlockHardMode, userData: "ui_hard_mode");

        // 读描述 key 给 UI 显示
        var descKey = _table.GetDesc("unlockHardMode");
        Debug.Log($"[Example] 条件描述 key: {descKey}");
    }

    static void OnUnlockHardMode(in ConditionArgs args)
    {
        Debug.Log($"[Example] 解锁困难模式 feature={args.UserData}");
    }

    // ---- 手动验证（可在调试时调用）----

    public static void SimulateEvents()
    {
        EventBus.Instance.Send(new PlayerLevelChangedEvent(5));
        EventBus.Instance.Send(new CombatDamageEvent(100, 1));
        EventBus.Instance.Send(new QuestCompletedEvent(1001));
    }
}
