namespace MiniContract.Models;

/// <summary>
/// Cấu hình Webhook Endpoint nhận sự kiện Hợp đồng, Ký số, Hóa đơn ĐT &amp; Nhắc nợ kèm khóa HMAC-SHA256.
/// </summary>
public class WebhookEndpoint : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public string EndpointCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string EventsCsv { get; set; } = "contract.signed,invoice.issued,dunning.overdue";
    public bool IsActive { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 10;
    public int MaxRetries { get; set; } = 3;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lịch sử từng lần gửi Webhook kèm chữ ký HMAC-SHA256, mã HTTP, độ trễ và phản hồi từ đối tác.
/// </summary>
public class WebhookDeliveryAttempt : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public long EndpointId { get; set; }
    public string EndpointCode { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string EventType { get; set; } = "";
    public string EventId { get; set; } = "";
    public string PayloadJson { get; set; } = "{}";
    public string HmacSignature { get; set; } = "";
    public int AttemptNo { get; set; } = 1;
    public int HttpStatusCode { get; set; }
    /// <summary>Delivered | Failed | DeadLetter | Replayed</summary>
    public string Status { get; set; } = "Delivered";
    public long LatencyMs { get; set; }
    public string? ResponseBody { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime AttemptedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? NextRetryAtUtc { get; set; }
}

/// <summary>
/// Hàng đợi thư chết (Dead Letter Queue) lưu các sự kiện Webhook thất bại vượt ngưỡng thử lại để kiểm tra &amp; Replay.
/// </summary>
public class WebhookDlq : IOrgOwned
{
    public long Id { get; set; }
    public Guid OrgId { get; set; }
    public long DeliveryAttemptId { get; set; }
    public long EndpointId { get; set; }
    public string EndpointCode { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string EventType { get; set; } = "";
    public string EventId { get; set; } = "";
    public string PayloadJson { get; set; } = "{}";
    public string HmacSignature { get; set; } = "";
    public int RetryCount { get; set; }
    public int LastHttpStatusCode { get; set; }
    public string FailureReason { get; set; } = "";
    /// <summary>DeadLetter | Replayed | Resolved</summary>
    public string Status { get; set; } = "DeadLetter";
    public DateTime QuarantinedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReplayedAtUtc { get; set; }
    public string? ReplayedBy { get; set; }
}
