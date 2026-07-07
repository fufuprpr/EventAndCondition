namespace GameFramework.Conditions
{
    /// <summary>触发回调参数。</summary>
    public readonly struct ConditionArgs
    {
        public readonly int Id;
        public readonly bool IsSatisfied;
        public readonly object UserData;

        public ConditionArgs(int id, bool isSatisfied, object userData)
        {
            Id = id;
            IsSatisfied = isSatisfied;
            UserData = userData;
        }
    }

    public delegate void ConditionReaction(in ConditionArgs args);
}
