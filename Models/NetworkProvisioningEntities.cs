namespace MiniContract.Models;

/// <summary>
/// Bản ghi cấp phát Tenant Network (tương đương MQ_Mst_Network / MstSv_Mst_Network / MstSv_OrgInNetwork trong ToolGenNetWork).
/// </summary>
public class NetworkTenantProvision : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string NetworkID { get; set; } = "";
    public string OrgIDSln { get; set; } = "";
    public string MST { get; set; } = "";
    public string TenantName { get; set; } = "";
    public string? DealerCode { get; set; }
    public string? GovTaxID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string AdminUserCode { get; set; } = "ADMIN";
    public string? AdminEmail { get; set; }
    public string PackageCode { get; set; } = "BUSINESS-5000";
    public decimal QuotaTotal { get; set; } = 5000m;
    public decimal QuotaIssued { get; set; } = 5000m;
    public decimal QuotaUsed { get; set; }
    public decimal QuotaRemain { get; set; } = 5000m;
    public string TemplateBundleCode { get; set; } = "BUNDLE-HDDV-ENT";
    public string SeqPrefix { get; set; } = "VC-";
    public int SeqLength { get; set; } = 4;
    public string SigningMode { get; set; } = "SEQUENTIAL";
    public string DefaultSignType { get; set; } = "USBTOKEN";
    public string ChannelContract { get; set; } = "EMAIL";
    public string ChannelOTP { get; set; } = "EMAIL";
    public bool FlagCheckOTP { get; set; } = true;
    public bool FlagRBACBootstrapped { get; set; } = true;
    public bool FlagTemplatesSynced { get; set; } = true;
    public string ProvisionStatus { get; set; } = "ACTIVE"; // QUEUED | PROVISIONED | ACTIVE | SUSPENDED
    public string? WSUrlAddr { get; set; }
    public string? DBName { get; set; }
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
    public string CreatedBy { get; set; } = "system";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ProvisionedAt { get; set; }

    public List<NetworkProvisionEvent> Events { get; set; } = [];
}

/// <summary>
/// Nhật ký các bước cấp phát hạ tầng, quota, gói mẫu và bootstrap quy trình ký cho Tenant Network.
/// </summary>
public class NetworkProvisionEvent : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NetworkProvisionId { get; set; }
    public string NetworkID { get; set; } = "";
    public string StepCode { get; set; } = "";
    public string StepName { get; set; } = "";
    public string ControllerScope { get; set; } = "";
    public string Status { get; set; } = "COMPLETED";
    public string Detail { get; set; } = "";
    public string Actor { get; set; } = "system";
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;

    public NetworkTenantProvision? Provision { get; set; }
}
