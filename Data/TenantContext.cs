namespace MiniContract.Data;

/// <summary>Ngữ cảnh tenant của request. Middleware set OrgId (cookie org_key / header X-Api-Key), DbContext lọc.</summary>
public interface ITenantContext
{
    Guid OrgId { get; set; }
}

public sealed class TenantContext : ITenantContext
{
    /// <summary>Org mặc định (chỉ gán khi phiên đã xác thực hoặc trong ngữ cảnh seed/test hợp lệ).</summary>
    public static readonly Guid DefaultOrgId = new("55555555-5555-5555-5555-555555555555");
    public const string DefaultApiKey = "demo-contract";
    public const string CookieName = "org_key";

    /// <summary>Mặc định rỗng để request chưa xác thực không tự rơi vào dữ liệu đơn vị mặc định.</summary>
    public Guid OrgId { get; set; } = Guid.Empty;
}
