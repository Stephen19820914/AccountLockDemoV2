using Microsoft.AspNetCore.Identity;

namespace AccountLockDemo;

/// <summary>
/// 示範用帳號：demo / Demo@1234（一般使用者）、admin / Admin@1234（客服管理員）。
/// 正式環境請換成你的資料庫查詢，不可以保留這兩個帳號。
/// </summary>
public class DemoUserStore
{
    public record User(string Name, string PasswordHash, bool IsAdmin);

    private readonly PasswordHasher<string> _hasher = new();
    private readonly Dictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _dummyHash;

    public DemoUserStore()
    {
        _users["demo"] = new("demo", _hasher.HashPassword("", "Demo@1234"), false);
        _users["admin"] = new("admin", _hasher.HashPassword("", "Admin@1234"), true);
        _dummyHash = _hasher.HashPassword("", Guid.NewGuid().ToString());
    }

    /// <returns>帳密正確時回傳使用者，否則回傳 null</returns>
    public User? Verify(string userName, string password)
    {
        // 帳號不存在也照樣算一次雜湊，避免從回應時間猜出帳號是否存在
        _users.TryGetValue(userName, out var user);
        var result = _hasher.VerifyHashedPassword("", user?.PasswordHash ?? _dummyHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }
}
