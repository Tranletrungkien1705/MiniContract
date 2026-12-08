using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Phần mở rộng DbContext cho phân hệ ToolGenNetWork (Cấp phát Tenant Network, Quota, Gói mẫu &amp; Bootstrap Ký số).
/// </summary>
public partial class AppDbContext
{
    public DbSet<NetworkTenantProvision> NetworkTenantProvisions => Set<NetworkTenantProvision>();
    public DbSet<NetworkProvisionEvent> NetworkProvisionEvents => Set<NetworkProvisionEvent>();

    private void OnModelCreatingNetworkProvisioning(ModelBuilder b)
    {
        b.Entity<NetworkTenantProvision>(e =>
        {
            e.Property(x => x.QuotaTotal).HasPrecision(18, 2);
            e.Property(x => x.QuotaIssued).HasPrecision(18, 2);
            e.Property(x => x.QuotaUsed).HasPrecision(18, 2);
            e.Property(x => x.QuotaRemain).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.NetworkID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NetworkProvisionEvent>(e =>
        {
            e.HasOne(x => x.Provision)
                .WithMany(p => p.Events)
                .HasForeignKey(x => x.NetworkProvisionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OrgId, x.NetworkProvisionId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
