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
