using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    // Turbo-B Wave 2 — Địa giới hành chính, Khu vực, Giấy tờ, Nhóm-User & Thông báo
    public DbSet<ProvinceMaster> ProvinceMasters => Set<ProvinceMaster>();
    public DbSet<DistrictMaster> DistrictMasters => Set<DistrictMaster>();
    public DbSet<WardMaster> WardMasters => Set<WardMaster>();
    public DbSet<AreaMaster> AreaMasters => Set<AreaMaster>();
    public DbSet<CustomerInArea> CustomerInAreas => Set<CustomerInArea>();
    public DbSet<GovIdTypeMaster> GovIdTypeMasters => Set<GovIdTypeMaster>();
    public DbSet<SysUserInGroup> SysUserInGroups => Set<SysUserInGroup>();
    public DbSet<ManageNotify> ManageNotifies => Set<ManageNotify>();
    public DbSet<NotifyTypeMaster> NotifyTypeMasters => Set<NotifyTypeMaster>();
    public DbSet<UserInNotifyType> UserInNotifyTypes => Set<UserInNotifyType>();

    private void OnModelCreatingTurboBWave2(ModelBuilder b)
    {
        // Tránh đụng cột OrgId (Guid) vs OrgID (string) trên SQLite (case-insensitive)
        b.Entity<ContractType>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
        });
        b.Entity<CustomerGroup>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
        });
        b.Entity<CustomerSource>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
        });

        b.Entity<ProvinceMaster>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<DistrictMaster>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<WardMaster>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.WardCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<AreaMaster>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.AreaCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<CustomerInArea>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys, x.AreaCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<GovIdTypeMaster>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovIDType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysUserInGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ManageNotify>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NotifyTypeMaster>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<UserInNotifyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
