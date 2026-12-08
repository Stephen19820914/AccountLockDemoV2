# 同一 IP 用不同帳號登入錯誤超過 5 次，鎖定 IP 一天
 
ASP.NET Core Razor Pages，.NET 10，不需要額外的 NuGet 套件。
 
## 規則
 
| 項目 | 規則 |
|---|---|
| 鎖定條件 | 同一 IP 在 24 小時內用過 2 個以上帳號，錯誤總次數超過 5 次，也就是第 6 次錯誤時 |
| 鎖定對象 | 只鎖 IP，不鎖帳號；換其他 IP 仍可登入 |
| 鎖定期間 | 24 小時，期間密碼正確也不能登入，重啟網站也一樣 |
| 解鎖方式 | 時間到自動解鎖，錯誤次數歸零；誤鎖時客服可提前解鎖 |
| 抵銷錯誤 | 登入成功，會抵銷該帳號在這個 IP 的錯誤 |
 
### 計算範例
 
都是同一個 IP，中間沒有登入成功：
 
| 輸入錯誤的情況 | 結果 |
|---|---|
| A、B、C、D、E、F 各錯 1 次 | 第 6 次鎖 IP 一天 |
| A 錯 5 次，再換 B 錯 1 次 | 第 6 次鎖 IP 一天 |
| 只有 A 錯 6 次 | 不鎖，只用了一個帳號 |
 
### 同時生效的另一條規則
 
只用一個帳號一直錯，由這條規則處理：**同一帳號錯誤超過 10 次，鎖定帳號與 IP，須來電解鎖**。帳號的錯誤次數會合併不同 IP 計算，登入成功歸零，最長保留 90 天。兩條同時符合時，以來電解鎖為準。
 
## 登入流程
 
```mermaid
flowchart TD
    A[輸入帳號密碼] --> B{帳號或 IP 已鎖定？}
    B -- 是，暫時鎖定 --> T[拒絕登入，顯示幾點後可再登入]
    B -- 是，須來電解鎖 --> L[拒絕登入，顯示客服電話]
    B -- 否 --> C{密碼正確？}
    C -- 是 --> D[登入成功，抵銷錯誤次數]
    C -- 否 --> E[記錄錯誤]
    E --> F{同一帳號錯超過 10 次？}
    F -- 是 --> H[鎖定帳號與 IP] --> L
    F -- 否 --> G{此 IP 用過 2 個以上帳號，<br/>且共錯超過 5 次？}
    G -- 是 --> I[鎖定 IP 24 小時] --> T
    G -- 否 --> J[顯示再錯幾次會鎖定] --> A
```
 
## 執行方式
 
1. 依「完整程式碼」的路徑建立檔案，全部放在 `AccountLockDemo` 資料夾。
2. 在該資料夾執行 `dotnet run`，開啟畫面上顯示的網址。
3. 用下列示範帳號測試：
 
| 帳號 | 密碼 | 角色 |
|---|---|---|
| `demo` | `Demo@1234` | 一般使用者 |
| `admin` | `Admin@1234` | 客服管理員 |
 
測試前，先用另一台裝置或手機網路登入 `admin`，因為測試用的 IP 也會被鎖。
 
想快速測試自動解鎖，把 `IpLockHours` 改成 `0.01`（36 秒）。
 
## 客服解鎖步驟
 
1. 請來電者提供帳號，以及登入頁上顯示的 IP。IP 被鎖一天時，頁面不會顯示客服電話。
2. 核對來電者身分。
3. 登入管理員帳號，開啟 `/Admin/Locks`。
4. 選擇解鎖方式：
   - IP 被鎖一天但屬於誤鎖：按該 IP 的「解鎖 IP」，可提前解鎖。
   - 帳號被鎖，來電者自己輸錯：按「解鎖帳號＋IP」。
   - 帳號被鎖，來電者說不是自己輸錯：按「只解鎖帳號」，鎖住的 IP 可能是攻擊者。
 
每次鎖定與解鎖都會留下時間和執行者的紀錄。
 
### 管理員也被鎖住時
 
在伺服器的網站資料夾執行：
 
```bash
dotnet AccountLockDemo.dll unlock account admin
dotnet AccountLockDemo.dll unlock ip 203.0.113.5
```
 
開發時改用 `dotnet run -- unlock account admin`。
 
## 設定（`appsettings.json`）
 
| 設定 | 預設 | 說明 |
|---|---|---|
| `MaxIpFailures` | 5 | 同一 IP 用不同帳號，允許的錯誤總次數 |
| `IpLockHours` | 24 | 鎖定 IP 幾小時 |
| `MaxFailures` | 10 | 同一帳號允許的錯誤次數 |
| `IpFailureWindowHours` | 24 | IP 累計最近幾小時的錯誤 |
| `ProgressiveDelay` | false | 改成 `true`，鎖定前也會越等越久 |
| `SupportPhone` | 02-0000-0000 | 客服電話，**請換成真的號碼** |
| `NeverLockIps` | 空 | 不鎖定的 IP，例如公司共用的對外 IP |
| `TrustedProxies` | 空 | Nginx 或負載平衡的 IP |
 
## 上線前檢查
 
- [ ] `SupportPhone` 換成真的客服電話
- [ ] `DemoUserStore` 換成資料庫查詢，移除示範帳號
- [ ] 啟用 HTTPS
- [ ] 公司對外 IP 填入 `NeverLockIps`，否則幾個人各打錯一兩次，全公司就可能被鎖一天
- [ ] 前面有 Nginx 或負載平衡時，填入 `TrustedProxies`，否則一鎖就是所有人
- [ ] 網站開放給一般大眾時，評估調高 `MaxIpFailures` 或縮短 `IpLockHours`，因為學校和手機網路常多人共用 IP
- [ ] 網站對 `App_Data` 有寫入權限，部署時不會刪除它
- [ ] `/Admin` 限內網使用，管理員帳號用不易猜到的名稱
- [ ] 多台伺服器時，鎖定紀錄改存資料庫
 
**已知限制**
 
- 攻擊者換 IP 就能繼續試，所以仍需要同一帳號的 10 次規則。
- 別人只要知道帳號，就能故意輸錯 10 次以上把它鎖住。
 
## 完整程式碼
 
### `AccountLockDemo.csproj`
 
專案檔
 
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- 鎖定紀錄不可以跟著發佈 -->
    <Content Remove="App_Data/**" />
  </ItemGroup>
</Project>
```
 
### `appsettings.json`
 
設定
 
```json
{
  "LoginLock": {
    "MaxFailures": 10,
    "MaxIpFailures": 5,
    "IpFailureWindowHours": 24,
    "IpLockHours": 24,
    "ProgressiveDelay": false,
    "SupportPhone": "02-0000-0000",
    "NeverLockIps": []
  },
  "TrustedProxies": []
}
```
 
### `Program.cs`
 
啟動設定與緊急解鎖指令
 
```csharp
using System.Net;
using AccountLockDemo;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
 
var builder = WebApplication.CreateBuilder(args);
 
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizePage("/Index");
    o.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
});
builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly", p => p.RequireRole("Admin")));
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Login";
        o.AccessDeniedPath = "/Login";
    });
 
builder.Services.Configure<LoginLockOptions>(builder.Configuration.GetSection("LoginLock"));
builder.Services.AddSingleton<LockStore>();
builder.Services.AddSingleton<LoginLockService>();
builder.Services.AddSingleton<DemoUserStore>();
 
// 前面有 Nginx 或負載平衡時，在 appsettings.json 的 TrustedProxies 填入它的 IP。
// 沒設定的話，所有人都會被當成同一個 IP，一鎖就全部鎖住！
var proxies = builder.Configuration.GetSection("TrustedProxies").Get<string[]>() ?? [];
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var proxy in proxies) o.KnownProxies.Add(IPAddress.Parse(proxy));
});
 
var app = builder.Build();
 
// 緊急解鎖：管理員自己也被鎖住時，在伺服器上執行
//   dotnet AccountLockDemo.dll unlock account admin
//   dotnet AccountLockDemo.dll unlock ip 203.0.113.5
if (args is ["unlock", var kindText, var value])
{
    if (!Enum.TryParse<LockKind>(kindText, ignoreCase: true, out var kind))
    {
        Console.WriteLine("用法：unlock account <帳號> 或 unlock ip <IP>");
        return;
    }
    var unlocked = await app.Services.GetRequiredService<LoginLockService>()
        .UnlockAsync(kind, value, "伺服器指令");
    Console.WriteLine(unlocked ? $"已解鎖：{value}" : $"沒有鎖定：{value}");
    return;
}
 
if (proxies.Length > 0) app.UseForwardedHeaders();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
```
 
### `LoginLockOptions.cs`
 
設定類別
 
```csharp
namespace AccountLockDemo;
 
public class LoginLockOptions
{
    /// <summary>同一帳號允許的錯誤次數。10 代表第 11 次錯誤時鎖定帳號與 IP，須來電解鎖。</summary>
    public int MaxFailures { get; set; } = 10;
 
    /// <summary>同一 IP 用不同帳號（2 個以上）允許的錯誤總次數。5 代表第 6 次錯誤時暫時鎖定 IP。</summary>
    public int MaxIpFailures { get; set; } = 5;
 
    /// <summary>上述情況鎖定 IP 幾小時，時間到自動解鎖。</summary>
    public double IpLockHours { get; set; } = 24;
 
    /// <summary>IP 只累計最近幾小時的錯誤（帳號則累計到登入成功為止，最長 90 天）。</summary>
    public int IpFailureWindowHours { get; set; } = 24;
 
    /// <summary>鎖定前是否也要越等越久：第 3 次錯誤起等 5、10、20 秒…最長 15 分鐘。</summary>
    public bool ProgressiveDelay { get; set; }
 
    /// <summary>顯示在登入頁的客服電話。</summary>
    public string SupportPhone { get; set; } = "";
 
    /// <summary>不鎖定的 IP，例如公司共用的對外 IP。帳號仍然會鎖。</summary>
    public string[] NeverLockIps { get; set; } = [];
}
```
 
### `LockStore.cs`
 
鎖定紀錄的儲存
 
```csharp
using System.Text.Json;
 
namespace AccountLockDemo;
 
public enum LockKind { Account, Ip }
 
public class FailureRecord
{
    public string Account { get; set; } = "";
    public string Ip { get; set; } = "";
    public DateTimeOffset Time { get; set; }
    public bool CountsForAccount { get; set; } = true;
    public bool CountsForIp { get; set; } = true;
}
 
/// <param name="Related">鎖帳號時記錄觸發的 IP；鎖 IP 時記錄當時輸入的帳號</param>
/// <param name="LockedUntil">自動解鎖時間；null 代表必須來電解鎖</param>
public record LockRecord(
    LockKind Kind, string Value, string Related, DateTimeOffset LockedAt,
    DateTimeOffset? LockedUntil = null);
 
public record AuditRecord(DateTimeOffset Time, string Action, LockKind Kind, string Value, string By);
 
public class LockState
{
    public List<FailureRecord> Failures { get; set; } = [];
    public List<LockRecord> Locks { get; set; } = [];
    public List<AuditRecord> Audit { get; set; } = [];
 
    public bool IsLocked(LockKind kind, string value) =>
        Locks.Any(x => x.Kind == kind && x.Value == value);
}
 
/// <summary>
/// 把鎖定紀錄存成檔案，重新啟動後仍然有效。適用單一伺服器；
/// 多台伺服器請改存資料庫，並用交易與鎖定確保同一時間只有一個登入在處理。
/// </summary>
public class LockStore
{
    private readonly string _file;
    private readonly SemaphoreSlim _gate = new(1, 1);
 
    public LockStore(IHostEnvironment env)
    {
        var folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "login-locks.json");
    }
 
    /// <summary>獨佔執行：讀取、處理、存檔期間，其他請求與其他程序都要排隊。</summary>
    public async Task<T> RunAsync<T>(Func<LockState, Task<T>> work)
    {
        await _gate.WaitAsync();
        try
        {
            await using var processLock = await AcquireProcessLockAsync();
 
            // 檔案損毀時會丟出例外而不是當成沒有鎖定，避免鎖定失效
            var state = File.Exists(_file)
                ? JsonSerializer.Deserialize<LockState>(await File.ReadAllTextAsync(_file))!
                : new LockState();
 
            var result = await work(state);
 
            // 先寫暫存檔再取代，避免寫到一半當機而損毀
            await File.WriteAllTextAsync(_file + ".tmp", JsonSerializer.Serialize(state));
            File.Move(_file + ".tmp", _file, overwrite: true);
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }
 
    private async Task<FileStream> AcquireProcessLockAsync()
    {
        for (var i = 0; ; i++)
        {
            try
            {
                return new FileStream(_file + ".lock", FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (i < 500)
            {
                await Task.Delay(20);
            }
        }
    }
}
```
 
### `LoginLockService.cs`
 
核心：計數、鎖定、解鎖
 
```csharp
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
 
namespace AccountLockDemo;
 
public enum LoginStatus { Success, WrongPassword, MustWait, Locked }
 
/// <param name="Remaining">還可以再錯幾次，再多錯一次就鎖定</param>
/// <param name="LockedUntil">Locked 時的自動解鎖時間；null 代表必須來電解鎖</param>
public record LoginResult(
    LoginStatus Status, int Remaining = 0, int WaitSeconds = 0, DateTimeOffset? LockedUntil = null);
 
public class LoginLockService(LockStore store, IOptions<LoginLockOptions> options)
{
    private static readonly TimeSpan AccountMemory = TimeSpan.FromDays(90);
    private readonly LoginLockOptions _options = options.Value;
 
    /// <summary>
    /// 所有登入都必須經過這裡。verifyPassword 只有在帳號和 IP 都沒鎖定時才會執行，
    /// 而且一次只處理一個登入，同時送出大量請求也無法多猜。
    /// </summary>
    public Task<LoginResult> TryLoginAsync(
        IPAddress? remoteIp, string userName, Func<Task<bool>> verifyPassword)
    {
        var ip = NormalizeIp(remoteIp);
        var account = NormalizeAccount(userName);
 
        return store.RunAsync(async state =>
        {
            var now = DateTimeOffset.UtcNow;
            var ipCanLock = !_options.NeverLockIps.Any(x => NormalizeIp(x) == ip);
            state.Failures.RemoveAll(x => x.Time < now - AccountMemory);
            ExpireLocks(state, now);
 
            // 1. 已鎖定：密碼正確也不給登入
            if (FindLock(state, account, ip, ipCanLock) is { } existing) return existing;
 
            // 2. 等待時間還沒到（ProgressiveDelay 開啟時才有）
            var wait = GetWaitSeconds(state, account, ip, now);
            if (wait > 0) return new LoginResult(LoginStatus.MustWait, WaitSeconds: wait);
 
            // 3. 密碼正確
            if (await verifyPassword())
            {
                foreach (var f in state.Failures.Where(x => x.Account == account))
                {
                    f.CountsForAccount = false;
                    // 只抵銷「這個帳號在這個 IP」的錯誤，
                    // 攻擊者用自己的帳號登入，洗不掉他猜別人密碼的紀錄
                    if (f.Ip == ip) f.CountsForIp = false;
                }
                RemoveUnused(state);
                return new LoginResult(LoginStatus.Success);
            }
 
            // 4. 密碼錯誤：記錄，超過上限就鎖定
            now = DateTimeOffset.UtcNow;
            state.Failures.Add(new FailureRecord { Account = account, Ip = ip, Time = now });
 
            var accountFailures = state.Failures.Count(x => x.CountsForAccount && x.Account == account);
            var ipFailures = state.Failures.Where(x => x.CountsForIp && x.Ip == ip &&
                x.Time > now.AddHours(-_options.IpFailureWindowHours)).ToList();
            var manyAccounts = ipCanLock && ipFailures.Select(x => x.Account).Distinct().Count() > 1;
 
            if (accountFailures > _options.MaxFailures)
            {
                // 規則一：同一帳號錯超過 10 次，帳號與 IP 都鎖，須來電解鎖
                AddLock(state, LockKind.Account, account, ip, now, null);
                if (ipCanLock) AddLock(state, LockKind.Ip, ip, account, now, null);
            }
            else if (manyAccounts && ipFailures.Count > _options.MaxIpFailures)
            {
                // 規則二：同一 IP 用不同帳號錯超過 5 次，只鎖 IP 一天，自動解鎖
                AddLock(state, LockKind.Ip, ip, account, now, now.AddHours(_options.IpLockHours));
            }
            if (FindLock(state, account, ip, ipCanLock) is { } added) return added;
 
            var remaining = _options.MaxFailures - accountFailures;
            if (manyAccounts) remaining = Math.Min(remaining, _options.MaxIpFailures - ipFailures.Count);
 
            return new LoginResult(LoginStatus.WrongPassword, remaining,
                GetWaitSeconds(state, account, ip, now));
        });
    }
 
    /// <summary>解鎖並把錯誤次數歸零。</summary>
    public Task<bool> UnlockAsync(LockKind kind, string value, string by)
    {
        value = kind == LockKind.Account ? NormalizeAccount(value) : NormalizeIp(value);
 
        return store.RunAsync(state =>
        {
            var removed = state.Locks.RemoveAll(x => x.Kind == kind && x.Value == value) > 0;
            if (removed)
            {
                ResetFailures(state, kind, value);
                AddAudit(state, "解鎖", kind, value, by);
            }
            return Task.FromResult(removed);
        });
    }
 
    public Task<LockState> GetStateAsync() => store.RunAsync(state =>
    {
        ExpireLocks(state, DateTimeOffset.UtcNow);
        return Task.FromResult(state);
    });
 
    private static LoginResult? FindLock(LockState state, string account, string ip, bool ipCanLock)
    {
        var locks = state.Locks.Where(x =>
            (x.Kind == LockKind.Account && x.Value == account) ||
            (ipCanLock && x.Kind == LockKind.Ip && x.Value == ip)).ToList();
        if (locks.Count == 0) return null;
 
        // 只要有一個需要來電解鎖，就以來電解鎖為準
        var until = locks.Any(x => x.LockedUntil is null) ? null : locks.Max(x => x.LockedUntil);
        return new LoginResult(LoginStatus.Locked, LockedUntil: until);
    }
 
    /// <summary>移除到期的鎖定，並把該 IP 的錯誤次數歸零。</summary>
    private static void ExpireLocks(LockState state, DateTimeOffset now)
    {
        foreach (var x in state.Locks.Where(x => x.LockedUntil <= now).ToList())
        {
            state.Locks.Remove(x);
            ResetFailures(state, x.Kind, x.Value);
            AddAudit(state, "到期自動解鎖", x.Kind, x.Value, "系統");
        }
    }
 
    private static void ResetFailures(LockState state, LockKind kind, string value)
    {
        foreach (var f in state.Failures)
        {
            if (kind == LockKind.Account && f.Account == value) f.CountsForAccount = false;
            if (kind == LockKind.Ip && f.Ip == value) f.CountsForIp = false;
        }
        RemoveUnused(state);
    }
 
    public static string NormalizeIp(IPAddress? ip)
    {
        if (ip is null) return "unknown";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetworkV6 || IPAddress.IsLoopback(ip))
            return ip.ToString();
 
        // 一個用戶通常有整段 IPv6 /64，只鎖單一位址換一個就能繞過
        var bytes = ip.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }
 
    private static string NormalizeIp(string value) =>
        IPAddress.TryParse(value.Trim().Split('/')[0], out var ip) ? NormalizeIp(ip) : value.Trim();
 
    // 全形半形、大小寫視為同一帳號；SQL Server 常見的中文定序也是如此，否則換個寫法就能繞過
    private static string NormalizeAccount(string name) =>
        name.Normalize(NormalizationForm.FormKC).Trim().ToUpperInvariant();
 
    private int GetWaitSeconds(LockState state, string account, string ip, DateTimeOffset now)
    {
        if (!_options.ProgressiveDelay) return 0;
        var mine = state.Failures
            .Where(x => x.CountsForAccount && x.Account == account && x.Ip == ip).ToList();
        if (mine.Count < 3) return 0;
        var delay = Math.Min(5 * Math.Pow(2, Math.Min(mine.Count - 3, 20)), 15 * 60);
        return (int)Math.Ceiling(Math.Max(0, (mine.Max(x => x.Time).AddSeconds(delay) - now).TotalSeconds));
    }
 
    private static void AddLock(
        LockState state, LockKind kind, string value, string related,
        DateTimeOffset now, DateTimeOffset? until)
    {
        if (state.IsLocked(kind, value)) return;
        state.Locks.Add(new LockRecord(kind, value, related, now, until));
        AddAudit(state, until is null ? "鎖定（須來電解鎖）" : "鎖定（自動解鎖）", kind, value, "系統");
    }
 
    private static void AddAudit(LockState state, string action, LockKind kind, string value, string by)
    {
        state.Audit.Add(new AuditRecord(DateTimeOffset.UtcNow, action, kind, value, by));
        if (state.Audit.Count > 1000) state.Audit.RemoveAt(0);
    }
 
    private static void RemoveUnused(LockState state) =>
        state.Failures.RemoveAll(x => !x.CountsForAccount && !x.CountsForIp);
}
```
 
### `DemoUserStore.cs`
 
示範帳號，上線前要換掉
 
```csharp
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
```
 
### `Pages/_ViewImports.cshtml`
 
共用設定
 
```cshtml
@using AccountLockDemo
@namespace AccountLockDemo.Pages
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```
 
### `Pages/Login.cshtml`
 
登入頁畫面
 
```cshtml
@page
@model LoginModel
<!DOCTYPE html>
<html lang="zh-Hant">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>登入</title>
    <style>
        body { font-family: system-ui, sans-serif; background: #f3f4f6; display: grid; place-items: center; min-height: 100vh; margin: 0; }
        form { background: #fff; padding: 2rem; border-radius: 12px; width: min(320px, 80vw); box-shadow: 0 2px 12px #0002; }
        h1 { margin-top: 0; font-size: 1.4rem; }
        input { width: 100%; box-sizing: border-box; padding: .6rem; margin: .3rem 0 1rem; font-size: 1rem; }
        button { width: 100%; padding: .7rem; font-size: 1rem; border: 0; border-radius: 6px; background: #1d4ed8; color: #fff; }
        button:disabled { background: #6b7280; }
        .error { color: #b91c1c; }
        .locked { background: #fef2f2; padding: .8rem; border-radius: 6px; line-height: 1.6; overflow-wrap: anywhere; }
        .error ul { list-style: none; padding: 0; }
    </style>
</head>
<body>
    <form method="post">
        <h1>登入</h1>
        <div asp-validation-summary="All" class="error" role="alert"></div>
        @if (Model.LockedUntil is { } until)
        {
            <p class="locked">
                <strong><time datetime="@until.ToString("O")">@until.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")</time></strong>
                之後才能再登入。<br />
                您的 IP：<strong>@Model.ClientIp</strong>
            </p>
        }
        else if (Model.IsLocked)
        {
            <p class="locked">
                請來電 <strong>@Model.SupportPhone</strong> 解鎖後再登入。<br />
                來電時請提供您的帳號，以及 IP：<strong>@Model.ClientIp</strong>
            </p>
        }
        <input type="hidden" asp-for="ReturnUrl" />
 
        <label asp-for="UserName">帳號</label>
        <input asp-for="UserName" autocomplete="username" />
 
        <label asp-for="Password">密碼</label>
        <input asp-for="Password" type="password" autocomplete="current-password" />
 
        <button id="submit" data-wait="@Model.WaitSeconds">登入</button>
    </form>
 
    <script>
        // 倒數只是提示使用者，真正的限制在伺服器端
        const button = document.getElementById('submit');
        const endsAt = Date.now() + Number(button.dataset.wait) * 1000;
        function tick() {
            const left = Math.ceil((endsAt - Date.now()) / 1000);
            button.disabled = left > 0;
            button.textContent = left > 0 ? `請等待 ${left} 秒` : '登入';
            if (left > 0) setTimeout(tick, 250);
        }
        tick();
    </script>
</body>
</html>
```
 
### `Pages/Login.cshtml.cs`
 
登入頁邏輯
 
```csharp
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
 
namespace AccountLockDemo.Pages;
 
public class LoginModel(
    LoginLockService loginLock, DemoUserStore users, IOptions<LoginLockOptions> options) : PageModel
{
    [BindProperty, Required(ErrorMessage = "請輸入帳號"), StringLength(100)]
    public string UserName { get; set; } = "";
 
    [BindProperty, Required(ErrorMessage = "請輸入密碼"), StringLength(200)]
    public string Password { get; set; } = "";
 
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }
 
    public int WaitSeconds { get; private set; }
    public bool IsLocked { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public string SupportPhone => options.Value.SupportPhone;
    public string ClientIp => LoginLockService.NormalizeIp(HttpContext.Connection.RemoteIpAddress);
 
    public void OnGet() => ModelState.Clear();
 
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
 
        DemoUserStore.User? user = null;
        var result = await loginLock.TryLoginAsync(
            HttpContext.Connection.RemoteIpAddress, UserName,
            () =>
            {
                user = users.Verify(UserName.Trim(), Password);
                return Task.FromResult(user is not null);
            });
 
        WaitSeconds = result.WaitSeconds;
 
        switch (result.Status)
        {
            case LoginStatus.Locked:
                IsLocked = true;
                LockedUntil = result.LockedUntil;
                Response.StatusCode = StatusCodes.Status403Forbidden;
                ModelState.AddModelError("", LockedUntil is null
                    ? "錯誤次數過多，帳號或 IP 已鎖定"
                    : "此 IP 用不同帳號登入錯誤次數過多，已暫時鎖定");
                return Page();
 
            case LoginStatus.MustWait:
                Response.StatusCode = StatusCodes.Status429TooManyRequests;
                ModelState.AddModelError("", "請等待倒數結束後再試");
                return Page();
 
            case LoginStatus.WrongPassword:
                ModelState.AddModelError("", $"帳號或密碼錯誤，再錯 {result.Remaining + 1} 次就會鎖定");
                return Page();
        }
 
        var claims = new List<Claim> { new(ClaimTypes.Name, user!.Name) };
        if (user.IsAdmin) claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        await HttpContext.SignInAsync(new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
 
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
    }
}
```
 
### `Pages/Index.cshtml`
 
首頁畫面
 
```cshtml
@page
@model IndexModel
<!DOCTYPE html>
<html lang="zh-Hant">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>首頁</title>
</head>
<body>
    <h1>登入成功，@User.Identity!.Name</h1>
    @if (User.IsInRole("Admin"))
    {
        <p><a asp-page="/Admin/Locks">來電解鎖管理</a></p>
    }
    <form method="post" asp-page-handler="Logout"><button>登出</button></form>
</body>
</html>
```
 
### `Pages/Index.cshtml.cs`
 
首頁邏輯（登出）
 
```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
 
namespace AccountLockDemo.Pages;
 
public class IndexModel : PageModel
{
    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }
}
```
 
### `Pages/Admin/Locks.cshtml`
 
來電解鎖管理頁畫面
 
```cshtml
@page
@model AccountLockDemo.Pages.Admin.LocksModel
@functions {
    static string KindName(LockKind kind) => kind == LockKind.Account ? "帳號" : "IP";
    static string Local(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}
<!DOCTYPE html>
<html lang="zh-Hant">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>來電解鎖管理</title>
    <style>
        body { font-family: system-ui, sans-serif; max-width: 960px; margin: 2rem auto; padding: 0 1rem; }
        .scroll { overflow-x: auto; }
        table { border-collapse: collapse; width: 100%; }
        th, td { text-align: left; padding: .6rem; border-bottom: 1px solid #d1d5db; }
        form { display: inline; }
        button { padding: .5rem .8rem; margin: .1rem; }
        .ok { color: #15803d; }
    </style>
</head>
<body>
    <h1>來電解鎖管理</h1>
    <p>解鎖前請先核對來電者身分。來電者說不是自己輸入錯誤時，請選「只解鎖帳號」，鎖住的 IP 可能是攻擊者。</p>
    @if (Model.Message is not null)
    {
        <p class="ok" role="status">@Model.Message</p>
    }
 
    <h2>目前鎖定（@Model.State.Locks.Count）</h2>
    <div class="scroll">
        <table>
            <tr><th>類型</th><th>鎖定對象</th><th>相關 IP／帳號</th><th>鎖定時間</th><th>自動解鎖</th><th></th></tr>
            @foreach (var x in Model.State.Locks.OrderByDescending(x => x.LockedAt))
            {
                <tr>
                    <td>@KindName(x.Kind)</td>
                    <td>@x.Value</td>
                    <td>@x.Related</td>
                    <td>@Local(x.LockedAt)</td>
                    <td>@(x.LockedUntil is { } until ? Local(until) : "須來電解鎖")</td>
                    <td>
                        <form method="post" asp-page-handler="Unlock">
                            <input type="hidden" name="kind" value="@x.Kind" />
                            <input type="hidden" name="value" value="@x.Value" />
                            @if (x.Kind == LockKind.Account)
                            {
                                <button name="relatedIp" value="@x.Related">解鎖帳號＋IP</button>
                                <button>只解鎖帳號</button>
                            }
                            else
                            {
                                <button>解鎖 IP</button>
                            }
                        </form>
                    </td>
                </tr>
            }
        </table>
    </div>
 
    <h2>最近 20 筆紀錄</h2>
    <div class="scroll">
        <table>
            <tr><th>時間</th><th>動作</th><th>對象</th><th>執行者</th></tr>
            @foreach (var x in Model.State.Audit.AsEnumerable().Reverse().Take(20))
            {
                <tr><td>@Local(x.Time)</td><td>@x.Action</td><td>@KindName(x.Kind) @x.Value</td><td>@x.By</td></tr>
            }
        </table>
    </div>
    <p><a asp-page="/Index">回首頁</a></p>
</body>
</html>
```
 
### `Pages/Admin/Locks.cshtml.cs`
 
來電解鎖管理頁邏輯
 
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
 
namespace AccountLockDemo.Pages.Admin;
 
public class LocksModel(LoginLockService loginLock) : PageModel
{
    public LockState State { get; private set; } = new();
 
    [TempData]
    public string? Message { get; set; }
 
    public async Task OnGetAsync() => State = await loginLock.GetStateAsync();
 
    /// <param name="relatedIp">有值時一併解鎖這個 IP</param>
    public async Task<IActionResult> OnPostUnlockAsync(LockKind kind, string value, string? relatedIp)
    {
        if (!ModelState.IsValid) return BadRequest();
 
        var by = User.Identity!.Name!;
        await loginLock.UnlockAsync(kind, value, by);
        if (!string.IsNullOrEmpty(relatedIp)) await loginLock.UnlockAsync(LockKind.Ip, relatedIp, by);
 
        Message = $"已解鎖 {value} {relatedIp}";
        return RedirectToPage();
    }
}
```

 ##
 #
