namespace MiniContract.Models;

/// <summary>
/// Danh mục Kênh gửi thông báo &amp; Hợp đồng (Email / SMS / Zalo OA) - port 1:1 Mst_Channel.
/// </summary>
public class MasterChannelItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ChannelCode { get; set; } = "";
    public string ChannelType { get; set; } = "EMAIL"; // EMAIL | SMS | ZALO
    public string ChannelName { get; set; } = "";
    public string? ProviderName { get; set; }
    public string? AccountOrSender { get; set; }
    public string? FormCodeContract { get; set; }
    public string? FormCodeOTP { get; set; }
    public string? FormCodeAccessKey { get; set; }
    public string? AppIdOrApiKey { get; set; }
    public string? OaIdOrBrandName { get; set; }
    public string? EndpointUrl { get; set; }
    public bool FlagConnect { get; set; } = true;
    public bool FlagDefault { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string? LUBy { get; set; }
}
