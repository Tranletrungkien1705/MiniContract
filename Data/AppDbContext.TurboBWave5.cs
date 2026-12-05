using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    // Turbo-B Wave 5 (FINAL) — Mst_Product/LoadData, Contract_Contract (LoadContract_ContractParty, Modal_Mst_Customer, Scripts_Pdf_Multi, Template), Idealer (4 Surveys)
    public DbSet<ProductVariantExtension> ProductVariantExtensions => Set<ProductVariantExtension>();
    public DbSet<ContractPartyExtendedInfo> ContractPartyExtendedInfos => Set<ContractPartyExtendedInfo>();
    public DbSet<ContractPartyUser> ContractPartyUsers => Set<ContractPartyUser>();
    public DbSet<ParamContractElement> ParamContractElements => Set<ParamContractElement>();
    public DbSet<ContractTBodyRecord> ContractTBodyRecords => Set<ContractTBodyRecord>();
    public DbSet<ContractElementPdfConfig> ContractElementPdfConfigs => Set<ContractElementPdfConfig>();
    public DbSet<ContractPdfMultiRow> ContractPdfMultiRows => Set<ContractPdfMultiRow>();
    public DbSet<UserSignatureTemplate> UserSignatureTemplates => Set<UserSignatureTemplate>();
    public DbSet<IdealerSurveyConfig> IdealerSurveyConfigs => Set<IdealerSurveyConfig>();
    public DbSet<IdealerSurveyDispatchLog> IdealerSurveyDispatchLogs => Set<IdealerSurveyDispatchLog>();

    private void OnModelCreatingTurboBWave5(ModelBuilder b)
    {
        b.Entity<ProductVariantExtension>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.ProductCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractPartyExtendedInfo>(e =>
        {
            e.Property(x => x.OrgID).HasColumnName("SourceOrgID");
            e.HasIndex(x => new { x.OrgId, x.ContractPartyId }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.ContractCode, x.PartyCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractPartyUser>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ContractCode, x.PartyCode, x.UserCodeSysSign }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ParamContractElement>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ParamContractCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractTBodyRecord>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ContractCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractElementPdfConfig>(e =>
        {
            e.Property(x => x.PageWidth).HasPrecision(10, 2);
            e.Property(x => x.PageHeight).HasPrecision(10, 2);
            e.HasIndex(x => new { x.OrgId, x.ContractCode, x.ElementID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractPdfMultiRow>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BatchGuid, x.RowIdx });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<UserSignatureTemplate>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<IdealerSurveyConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<IdealerSurveyDispatchLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DealerCode, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
