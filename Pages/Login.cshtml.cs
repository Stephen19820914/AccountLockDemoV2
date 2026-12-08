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
