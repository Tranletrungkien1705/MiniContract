namespace MiniContract.Models;

/// <summary>
/// Chính sách nhắc nợ &amp; tính phí phạt chậm thanh toán theo từng phân khúc hợp đồng / hóa đơn.
/// </summary>
public class DunningPolicy
{
    public string Code { get; set; } = "STANDARD";
    public string Name { get; set; } = "Chính sách chuẩn B2B";
    public int GracePeriodDays { get; set; } = 3;
    public decimal DailyLateFeePct { get; set; } = 0.05m;
    public decimal FlatLateFeeVnd { get; set; } = 0m;
    public decimal MaxLateFeePct { get; set; } = 8.0m;
    public int EscalateOnDay { get; set; } = 30;
    public bool AutoPauseOnDispute { get; set; } = true;
}

/// <summary>
/// Lịch nhắc nợ tự động (Cadence: +3d, +7d, +14d, +30d) &amp; cấu hình phí chậm trả.
/// </summary>
public class DunningSchedule : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public string ScheduleCode { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>STANDARD | STRICT | ENTERPRISE_GRACE</summary>
    public string PolicyCode { get; set; } = "STANDARD";
    /// <summary>Các mốc ngày quá hạn nhắc nợ, phân tách dấu phẩy (VD: "3,7,14,30").</summary>
    public string CadenceDaysCsv { get; set; } = "3,7,14,30";
    public int GracePeriodDays { get; set; } = 3;
    public decimal DailyLateFeePct { get; set; } = 0.05m;
    public decimal FlatLateFeeVnd { get; set; }
    public decimal MaxLateFeePct { get; set; } = 8.0m;
    /// <summary>EMAIL | SMS | ZALO | MULTI</summary>
    public string Channel { get; set; } = "EMAIL";
    public string SubjectTemplate { get; set; } = "Nhắc thanh toán quá hạn hợp đồng/hóa đơn {{TargetCode}}";
    public string BodyTemplate { get; set; } = "Kính gửi {{CustomerName}}, khoản công nợ {{TargetCode}} đã quá hạn {{DaysOverdue}} ngày. Tổng thanh toán gồm phí chậm trả: {{TotalDueVnd}}.";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Nhật ký thực thi nhắc nợ quá hạn (preview / tự động / thủ công / tạm dừng).
/// </summary>
public class DunningExecutionLog : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public long ScheduleId { get; set; }
    public string ScheduleCode { get; set; } = "";
    /// <summary>CONTRACT | INVOICE</summary>
    public string TargetType { get; set; } = "INVOICE";
    public long TargetId { get; set; }
    public string TargetCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public int DaysOverdue { get; set; }
    public int CadenceDay { get; set; }
    public decimal PrincipalVnd { get; set; }
    public decimal LateFeeVnd { get; set; }
    public decimal TotalDueVnd { get; set; }
    public string Channel { get; set; } = "EMAIL";
    /// <summary>Sent | Preview | Paused | Resumed | Skipped | Failed</summary>
    public string Status { get; set; } = "Sent";
    public string Message { get; set; } = "";
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Trạng thái tạm dừng / mở lại nhắc nợ trên từng Hợp đồng hoặc Hóa đơn.
/// </summary>
public class DunningPauseState : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    /// <summary>CONTRACT | INVOICE</summary>
    public string TargetType { get; set; } = "CONTRACT";
    public long TargetId { get; set; }
    public string TargetCode { get; set; } = "";
    public bool IsPaused { get; set; } = true;
    public string? Reason { get; set; }
    public string PausedBy { get; set; } = "system";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
