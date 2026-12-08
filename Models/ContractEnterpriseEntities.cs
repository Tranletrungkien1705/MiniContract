namespace MiniContract.Models;

/// <summary>Mẫu điều khoản hợp đồng có quản trị phiên bản (Clause Template Versioning).</summary>
public class ContractClauseTemplate : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ClauseCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "GENERAL"; // PAYMENT | CONFIDENTIALITY | SLA | FORCE_MAJEURE | DISPUTE | GENERAL
    public int VersionNo { get; set; } = 1;
    public string VersionTag { get; set; } = "v1.0";
    public string Body { get; set; } = "";
    public string? ChangeSummary { get; set; }
    public bool IsCurrent { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    public string Author { get; set; } = "system";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Nhật ký kiểm toán ký số hàng loạt (Bulk Signing Audit).</summary>
public class ContractBulkSignAudit : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string BatchGuid { get; set; } = "";
    public string SignMode { get; set; } = "USBTOKEN"; // USBTOKEN | SERVER | REMOTE
    public int TotalContracts { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public string Actor { get; set; } = "api";
    public string? CertSerial { get; set; }
    public string? ContractCodesSummary { get; set; }
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Nhật ký chuyển trạng thái quy trình phê duyệt &amp; ký kết hợp đồng đa bên.</summary>
public class ContractWorkflowAudit : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = "";
    public string FromStage { get; set; } = "Draft";
    public string ToStage { get; set; } = "LegalReview";
    public string SigningMode { get; set; } = "SEQUENTIAL";
    public string Action { get; set; } = "TRANSITION";
    public string Actor { get; set; } = "api";
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
