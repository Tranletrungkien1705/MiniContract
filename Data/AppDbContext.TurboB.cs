using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    // Turbo-B Wave 1 — Kênh gửi, Nhóm cấu hình, Mẫu gửi, Phân quyền
    public DbSet<ChannelConfig> ChannelConfigs => Set<ChannelConfig>();
    public DbSet<ChannelEmailConfig> ChannelEmailConfigs => Set<ChannelEmailConfig>();
    public DbSet<ChannelSmsConfig> ChannelSmsConfigs => Set<ChannelSmsConfig>();
    public DbSet<ChannelZaloConfig> ChannelZaloConfigs => Set<ChannelZaloConfig>();
    public DbSet<ColumnConfigGroup> ColumnConfigGroups => Set<ColumnConfigGroup>();
    public DbSet<SubmissionForm> SubmissionForms => Set<SubmissionForm>();
    public DbSet<SubmissionFormMessage> SubmissionFormMessages => Set<SubmissionFormMessage>();
    public DbSet<SubmissionFormZns> SubmissionFormZnsItems => Set<SubmissionFormZns>();
    public DbSet<ParamContractSubmissForm> ParamContractSubmissForms => Set<ParamContractSubmissForm>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<SysObjectFunction> SysObjectFunctions => Set<SysObjectFunction>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysAccess> SysAccesses => Set<SysAccess>();

    private void OnModelCreatingTurboB(ModelBuilder b)
    {
        b.Entity<ChannelConfig>(e => { e.Property(x => x.OrgID).HasColumnName("SourceOrgID"); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ChannelEmailConfig>(e => { e.Property(x => x.OrgID).HasColumnName("SourceOrgID"); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ChannelSmsConfig>(e => { e.Property(x => x.OrgID).HasColumnName("SourceOrgID"); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<ChannelZaloConfig>(e => { e.Property(x => x.OrgID).HasColumnName("SourceOrgID"); e.HasQueryFilter(x => x.OrgId == _orgId); });

        b.Entity<ColumnConfigGroup>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.ColumnConfigGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SubmissionForm>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.SubFormCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SubmissionFormMessage>(e =>
        {
            e.HasOne(x => x.SubmissionForm).WithMany(x => x.Messages).HasForeignKey(x => x.SubmissionFormId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SubmissionFormZns>(e =>
        {
            e.HasOne(x => x.SubmissionForm).WithMany(x => x.ZnsParams).HasForeignKey(x => x.SubmissionFormId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ParamContractSubmissForm>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ParamContractCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysObject>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysObjectFunction>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MenuObjectCode, x.FunctionObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysAccess>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
