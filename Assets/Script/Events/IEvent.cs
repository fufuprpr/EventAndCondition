namespace GameFramework.Events
{
    /// <summary>事件标记接口，所有事件 struct 必须实现。</summary>
    public interface IEvent { }

    /// <summary>
    /// ref 委托，用于可变事件（查询/管线）。
    /// Action&lt;T&gt; 无法传递 ref，需自定义委托。
    /// </summary>
    public delegate void RefEventHandler<T>(ref T evt) where T : struct, IEvent;
}
