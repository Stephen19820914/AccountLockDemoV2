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
