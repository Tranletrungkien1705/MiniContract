using System.ComponentModel.DataAnnotations.Schema;

namespace MiniContract.Models;

/// <summary>
/// Lịch thu cước &amp; thanh toán định kỳ gắn với Hợp đồng Điện tử
/// (hỗ trợ chu kỳ Monthly / Quarterly / Yearly và tự động phát hành Hóa đơn ĐT TT78).
/// </summary>
public class ContractSubscriptionSchedule : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public string SubscriptionCode { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string CustomerCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string PlanName { get; set; } = "";
    /// <summary>Monthly | Quarterly | Yearly</summary>
    public string BillingCycle { get; set; } = "Monthly";
    public decimal AmountVnd { get; set; }
    public decimal VatRatePct { get; set; } = 10m;
    public DateTime NextRunDateUtc { get; set; } = DateTime.UtcNow;
    /// <summary>Alias chuẩn hóa cho NextRunDateUtc phục vụ API /api/v1/recurring-schedules.</summary>
    [NotMapped]
    public DateTime NextBillingDate => NextRunDateUtc;
    public string? LastInvoicedPeriod { get; set; }
    public int IssuedCount { get; set; }
    /// <summary>Active | Paused | Cancelled</summary>
    public string Status { get; set; } = "Active";
    public bool AutoIssueTt78 { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lịch sử mỗi kỳ chạy cước &amp; phát hành Hóa đơn Điện tử TT78 theo từng lịch định kỳ.
/// Khóa duy nhất (OrgId, SubscriptionId, PeriodKey) đảm bảo chạy lặp lại không trùng hóa đơn.
/// </summary>
public class SubscriptionInvoiceRun : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public long SubscriptionId { get; set; }
    public string SubscriptionCode { get; set; } = "";
    public string PeriodKey { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public decimal NetAmountVnd { get; set; }
    public decimal VatAmountVnd { get; set; }
    public decimal TotalAmountVnd { get; set; }
    /// <summary>Issued | Skipped</summary>
    public string Status { get; set; } = "Issued";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Mô hình lịch biểu thanh toán định kỳ (/api/v1/recurring-schedules).</summary>
public sealed record BillingSchedule(
    long Id,
    string SubscriptionCode,
    string ContractCode,
    string CustomerCode,
    string CustomerName,
    string PlanName,
    string BillingCycle,
    decimal AmountVnd,
    decimal VatRatePct,
    DateTime NextBillingDate,
    string? LastInvoicedPeriod,
    int IssuedCount,
    string Status,
    bool AutoIssueTt78);

/// <summary>Mô hình hóa đơn định kỳ phát sinh từ lịch thu cước.</summary>
public sealed record RecurringInvoice(
    long Id,
    long SubscriptionId,
    string SubscriptionCode,
    string PeriodKey,
    string InvoiceNo,
    decimal NetAmountVnd,
    decimal VatAmountVnd,
    decimal TotalAmountVnd,
    string Status,
    DateTime IssuedAtUtc);
