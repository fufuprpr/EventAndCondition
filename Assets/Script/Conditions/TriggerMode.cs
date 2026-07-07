namespace GameFramework.Conditions
{
    /// <summary>触发器判定模式。</summary>
    public enum TriggerMode
    {
        /// <summary>只要当前满足即回调。</summary>
        Level,
        /// <summary>false→true 时回调一次。</summary>
        RisingEdge,
        /// <summary>true→false 时回调一次。</summary>
        FallingEdge,
        /// <summary>任一方向跳变时回调。</summary>
        BothEdge,
    }
}
