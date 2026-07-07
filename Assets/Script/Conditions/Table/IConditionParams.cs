namespace GameFramework.Conditions
{
    /// <summary>条件参数读取接口，值来自配置表。</summary>
    public interface IConditionParams
    {
        int GetInt(string key);
        float GetFloat(string key);
        bool GetBool(string key);
        string GetString(string key);
    }
}
