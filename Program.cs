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
