using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    // Turbo-B Wave 4 — Home, Mst_Customer, Mst_Product (BOM), EmailContent, ESign Notification
    public DbSet<CustomerDynamicField> CustomerDynamicFields => Set<CustomerDynamicField>();
    public DbSet<CustomerExtendedInfo> CustomerExtendedInfos => Set<CustomerExtendedInfo>();
    public DbSet<PrdBom> PrdBoms => Set<PrdBom>();
    public DbSet<EmailContentDispatchLog> EmailContentDispatchLogs => Set<EmailContentDispatchLog>();
    public DbSet<ESignNotificationRecord> ESignNotificationRecords => Set<ESignNotificationRecord>();
    public DbSet<HomeContactInquiry> HomeContactInquiries => Set<HomeContactInquiry>();

    private void OnModelCreatingTurboBWave4(ModelBuilder b)
    {
        b.Entity<CustomerDynamicField>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<CustomerExtendedInfo>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.CustomerId }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<PrdBom>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.mp_UPBuy).HasPrecision(18, 2);
            e.Property(x => x.mp_UPSell).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ProductCodeParent, x.ProductCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<EmailContentDispatchLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateType, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ESignNotificationRecord>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MessageCode, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<HomeContactInquiry>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
