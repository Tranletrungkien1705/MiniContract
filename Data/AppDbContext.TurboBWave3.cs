using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    // Turbo-B Wave 3 — Sys_User, Dashboard, Notification, OrderPO, ZaloCustomer, ESign OTP
    public DbSet<SysUserStopService> SysUserStopServices => Set<SysUserStopService>();
    public DbSet<InvoiceLicense> InvoiceLicenses => Set<InvoiceLicense>();
    public DbSet<RptContractForDashboard> RptContractForDashboards => Set<RptContractForDashboard>();
    public DbSet<NotificationSettingRecord> NotificationSettings => Set<NotificationSettingRecord>();
    public DbSet<NotificationSettingItemRecord> NotificationSettingItems => Set<NotificationSettingItemRecord>();
    public DbSet<OrdOrderPO> OrdOrderPOs => Set<OrdOrderPO>();
    public DbSet<ZaloCustomerInfo> ZaloCustomerInfos => Set<ZaloCustomerInfo>();
    public DbSet<ContractVerifyOtp> ContractVerifyOtps => Set<ContractVerifyOtp>();

    private void OnModelCreatingTurboBWave3(ModelBuilder b)
    {
        b.Entity<SysUserStopService>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceLicense>(e =>
        {
            e.Property(x => x.TotalQty).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyIssued).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyUsed).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyCancel).HasPrecision(18, 2);
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.Property(x => x.QtyRemain).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<RptContractForDashboard>(e =>
        {
            e.Property(x => x.TotalValExchange).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyContract).HasPrecision(18, 2);
            e.Property(x => x.TotalQty).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyIssued).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyUsed).HasPrecision(18, 2);
            e.Property(x => x.TotalQtyCancel).HasPrecision(18, 2);
            e.Property(x => x.QtyRemain).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MST, x.ReportType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NotificationSettingRecord>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NotificationSettingItemRecord>(e =>
        {
            e.HasOne(x => x.NotificationSetting)
             .WithMany(x => x.Items)
             .HasForeignKey(x => x.NotificationSettingId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OrgId, x.NotificationSettingId, x.SolutionCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<OrdOrderPO>(e =>
        {
            e.Property(x => x.TotalValOrdActual).HasPrecision(18, 2);
            e.Property(x => x.TotalValDiscountActual).HasPrecision(18, 2);
            e.Property(x => x.TotalPriceAfterDiscount).HasPrecision(18, 2);
            e.Property(x => x.TotalValPaid).HasPrecision(18, 2);
            e.Property(x => x.TotalValRemain).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.OrderPONo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ZaloCustomerInfo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.user_id }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractVerifyOtp>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ContractCode, x.UserCodeSign, x.OtpCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
