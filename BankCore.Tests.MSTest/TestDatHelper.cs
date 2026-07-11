namespace BankCore.Tests.MSTest;

public static class TestDataHelper
{
    private static readonly Dictionary<string, string> _configCache = new()
        {
            { "ValidAdminPassword", "P@ssword2026!" },
            { "ValidTellerPassword", "Secret2026#" },
            { "StandardUserPassword", "SecureUser123!" },
            { "ExpiredUserPassword", "OldPass123!" }
        };

    public static string GetConfigValue(string key)
    {
        if (_configCache.TryGetValue(key, out var value))
        {
            return value;
        }
        throw new KeyNotFoundException($"test configuration key '{key}' not found in runtime profile.");
    }
}
