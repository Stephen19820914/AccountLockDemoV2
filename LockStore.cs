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
