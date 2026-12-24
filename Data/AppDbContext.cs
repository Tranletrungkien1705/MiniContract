using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext : DbContext
{
    private Guid _orgId;
    private readonly ITenantContext _tenant;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options)
        => (_orgId, _tenant) = (tenant.OrgId, tenant);

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<ContractType> ContractTypes => Set<ContractType>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractParty> Parties => Set<ContractParty>();
    public DbSet<ContractSignature> Signatures => Set<ContractSignature>();
    public DbSet<ContractFile> ContractFiles => Set<ContractFile>();
    public DbSet<ContractElement> ContractElements => Set<ContractElement>();

    // Wave 2 — Modal hợp đồng
    public DbSet<ContractAttribute> ContractAttributes => Set<ContractAttribute>();
    public DbSet<ContractChecker> ContractCheckers => Set<ContractChecker>();
    public DbSet<ContractUserAccess> ContractUserAccesses => Set<ContractUserAccess>();
    public DbSet<ContractSendHist> ContractSendHists => Set<ContractSendHist>();
    public DbSet<FinishedContractReason> FinishedContractReasons => Set<FinishedContractReason>();

    // Wave 2 — Danh mục & Hàng hóa (Mst_Product)
    public DbSet<ProductTypeMaster> ProductTypeMasters => Set<ProductTypeMaster>();
    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();
    public DbSet<ProductBrand> ProductBrands => Set<ProductBrand>();
    public DbSet<VatRate> VatRates => Set<VatRate>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductDynamicField> ProductDynamicFields => Set<ProductDynamicField>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductFile> ProductFiles => Set<ProductFile>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();

    // Wave 3 — Chi nhánh / CKS, Khách hàng, Người dùng
    public DbSet<OrgBranch> OrgBranches => Set<OrgBranch>();
    public DbSet<OrgSignConfig> OrgSignConfigs => Set<OrgSignConfig>();
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();
    public DbSet<CustomerTypeMaster> CustomerTypeMasters => Set<CustomerTypeMaster>();
    public DbSet<CustomerSource> CustomerSources => Set<CustomerSource>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SysUser> SysUsers => Set<SysUser>();

    // Wave 5 — Mẫu hợp đồng (Contract_TempContract) & Thành phần hàng hóa (Prd_BOM)
    public DbSet<TempContract> TempContracts => Set<TempContract>();
    public DbSet<TempContractParty> TempContractParties => Set<TempContractParty>();
    public DbSet<TempContractUser> TempContractUsers => Set<TempContractUser>();
    public DbSet<TempContractElement> TempContractElements => Set<TempContractElement>();
    public DbSet<TempContractFile> TempContractFiles => Set<TempContractFile>();
    public DbSet<ProductBom> ProductBoms => Set<ProductBom>();

    // Wave 6 — Danh mục tham số khung PDF (Mst_ParamContractElement)
    public DbSet<ParamContractElement> ParamContractElements => Set<ParamContractElement>();

    // Wave 7 — Kết quả xử lý lô hợp đồng (Contract_Result)
    public DbSet<ContractBatchResult> ContractBatchResults => Set<ContractBatchResult>();

    // Phase 2D Enterprise Pro — Clause Versioning, Bulk Sign Audit, Multi-Party Workflow Audit
    public DbSet<ContractClauseTemplate> ContractClauseTemplates => Set<ContractClauseTemplate>();
    public DbSet<ContractBulkSignAudit> ContractBulkSignAudits => Set<ContractBulkSignAudit>();
    public DbSet<ContractWorkflowAudit> ContractWorkflowAudits => Set<ContractWorkflowAudit>();
    public DbSet<EmailGatewayConfig> EmailGatewayConfigs => Set<EmailGatewayConfig>();
    public DbSet<DocumentSignatureField> DocumentSignatureFields => Set<DocumentSignatureField>();

    // Fin Recurring Billing & TT78 Subscriptions
    public DbSet<ContractSubscriptionSchedule> ContractSubscriptionSchedules => Set<ContractSubscriptionSchedule>();
    public DbSet<SubscriptionInvoiceRun> SubscriptionInvoiceRuns => Set<SubscriptionInvoiceRun>();

    // Fin Automated Dunning & Overdue Reminders
    public DbSet<DunningSchedule> DunningSchedules => Set<DunningSchedule>();
    public DbSet<DunningExecutionLog> DunningExecutionLogs => Set<DunningExecutionLog>();
    public DbSet<DunningPauseState> DunningPauseStates => Set<DunningPauseState>();

    // Fin Webhook Delivery, HMAC & DLQ Replay Inspector
    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();
    public DbSet<WebhookDeliveryAttempt> WebhookDeliveryAttempts => Set<WebhookDeliveryAttempt>();
    public DbSet<WebhookDlq> WebhookDlqs => Set<WebhookDlq>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("minicontract");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();

        b.Entity<ContractType>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<Contract>(e =>
        {
            e.Property(x => x.Value).HasPrecision(18, 2);
            e.Property(x => x.CurrencyRate).HasPrecision(18, 4);
            e.Property(x => x.ValExchange).HasPrecision(18, 2);
            e.Property(x => x.ValPaymented).HasPrecision(18, 2);
            e.Property(x => x.ValRemain).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.IsOpen);
            e.Ignore(x => x.SignedCount);
            e.Ignore(x => x.DisplayNo);
            e.HasOne(x => x.Type).WithMany().HasForeignKey(x => x.TypeId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ContractParty>(e =>
        {
            e.Property(x => x.ValContract).HasPrecision(18, 2);
            e.Property(x => x.ValPaymented).HasPrecision(18, 2);
            e.Property(x => x.ValRemain).HasPrecision(18, 2);
            e.Property(x => x.ValExchange).HasPrecision(18, 2);
            e.HasOne(x => x.Contract).WithMany(x => x.Parties).HasForeignKey(x => x.ContractId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ContractSignature>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ContractFile>(e =>
        {
            e.HasOne(x => x.Contract).WithMany(x => x.Files).HasForeignKey(x => x.ContractId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ContractElement>(e =>
        {
            e.Property(x => x.ElementX).HasPrecision(10, 2);
            e.Property(x => x.ElementY).HasPrecision(10, 2);
            e.Property(x => x.ElementWidth).HasPrecision(10, 2);
            e.Property(x => x.ElementHeight).HasPrecision(10, 2);
            e.Property(x => x.PageWidth).HasPrecision(10, 2);
            e.Property(x => x.PageHeight).HasPrecision(10, 2);
            e.HasOne(x => x.Contract).WithMany(x => x.Elements).HasForeignKey(x => x.ContractId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Wave 2 — Modal hợp đồng
        b.Entity<ContractAttribute>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ContractChecker>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ContractUserAccess>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ContractSendHist>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<FinishedContractReason>().HasQueryFilter(x => x.OrgId == _orgId);

        // Wave 2 — Hàng hóa & danh mục
        b.Entity<ProductTypeMaster>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ProductGroup>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ProductBrand>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<VatRate>(e =>
        {
            e.Property(x => x.VATRate).HasPrecision(10, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductAttribute>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<ProductDynamicField>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<Product>(e =>
        {
            e.Property(x => x.ValConvert).HasPrecision(18, 4);
            e.Property(x => x.VATRate).HasPrecision(10, 2);
            e.Property(x => x.UPBuy).HasPrecision(18, 2);
            e.Property(x => x.UPSell).HasPrecision(18, 2);
            e.Property(x => x.QtyMaxSt).HasPrecision(18, 2);
            e.Property(x => x.QtyMinSt).HasPrecision(18, 2);
            e.Property(x => x.QtyEffSt).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ProductCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductImage>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.Images).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductFile>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.Files).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductAttributeValue>(e =>
        {
            e.HasOne(x => x.Product).WithMany(x => x.Attributes).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Wave 3 — Chi nhánh / CKS, Khách hàng, Người dùng
        b.Entity<OrgBranch>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<OrgSignConfig>(e =>
        {
            e.HasOne(x => x.OrgBranch).WithMany(x => x.SignConfigs).HasForeignKey(x => x.OrgBranchId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<CustomerGroup>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<CustomerTypeMaster>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<CustomerSource>().HasQueryFilter(x => x.OrgId == _orgId);
        b.Entity<Customer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysUser>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Wave 5 — Mẫu hợp đồng (Contract_TempContract) & Thành phần hàng hóa (Prd_BOM)
        b.Entity<TempContract>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TContractCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempContractParty>(e =>
        {
            e.HasOne(x => x.TempContract).WithMany(x => x.Parties).HasForeignKey(x => x.TempContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempContractUser>(e =>
        {
            e.HasOne(x => x.TempContract).WithMany(x => x.Users).HasForeignKey(x => x.TempContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempContractElement>(e =>
        {
            e.Property(x => x.ElementX).HasPrecision(10, 2);
            e.Property(x => x.ElementY).HasPrecision(10, 2);
            e.Property(x => x.ElementWidth).HasPrecision(10, 2);
            e.Property(x => x.ElementHeight).HasPrecision(10, 2);
            e.Property(x => x.PageWidth).HasPrecision(10, 2);
            e.Property(x => x.PageHeight).HasPrecision(10, 2);
            e.HasOne(x => x.TempContract).WithMany(x => x.Elements).HasForeignKey(x => x.TempContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempContractFile>(e =>
        {
            e.HasOne(x => x.TempContract).WithMany(x => x.Files).HasForeignKey(x => x.TempContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductBom>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.UPBuy).HasPrecision(18, 2);
            e.Property(x => x.UPSell).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ParentProductId, x.ProductCode }).IsUnique();
            e.HasOne(x => x.ParentProduct).WithMany().HasForeignKey(x => x.ParentProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Wave 6 — Danh mục tham số chuẩn (Mst_ParamContractElement)
        b.Entity<ParamContractElement>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ParamContractCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Wave 7 — Kết quả xử lý lô hợp đồng (Contract_Result)
        b.Entity<ContractBatchResult>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BatchGuid });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // Phase 2D Enterprise Pro
        b.Entity<ContractClauseTemplate>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ClauseCode, x.VersionNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ContractBulkSignAudit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BatchGuid });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ContractWorkflowAudit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ContractId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<EmailGatewayConfig>(e =>
        {
            e.HasIndex(x => x.OrgId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DocumentSignatureField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DocumentId, x.FieldKey }).IsUnique();
            e.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ContractSubscriptionSchedule>(e =>
        {
            e.Property(x => x.AmountVnd).HasPrecision(18, 2);
            e.Property(x => x.VatRatePct).HasPrecision(5, 2);
            e.HasIndex(x => new { x.OrgId, x.SubscriptionCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.Status, x.NextRunDateUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SubscriptionInvoiceRun>(e =>
        {
            e.Property(x => x.NetAmountVnd).HasPrecision(18, 2);
            e.Property(x => x.VatAmountVnd).HasPrecision(18, 2);
            e.Property(x => x.TotalAmountVnd).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.SubscriptionId, x.PeriodKey }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.IssuedAtUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<DunningSchedule>(e =>
        {
            e.Property(x => x.DailyLateFeePct).HasPrecision(8, 4);
            e.Property(x => x.FlatLateFeeVnd).HasPrecision(18, 2);
            e.Property(x => x.MaxLateFeePct).HasPrecision(6, 2);
            e.HasIndex(x => new { x.OrgId, x.ScheduleCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DunningExecutionLog>(e =>
        {
            e.Property(x => x.PrincipalVnd).HasPrecision(18, 2);
            e.Property(x => x.LateFeeVnd).HasPrecision(18, 2);
            e.Property(x => x.TotalDueVnd).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ExecutedAtUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DunningPauseState>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TargetType, x.TargetId }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<WebhookEndpoint>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.EndpointCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WebhookDeliveryAttempt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AttemptedAtUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WebhookDlq>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Status, x.QuarantinedAtUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        OnModelCreatingTurboB(b);
        OnModelCreatingTurboBWave2(b);
        OnModelCreatingTurboBWave3(b);
        OnModelCreatingTurboBWave4(b);
        OnModelCreatingTurboBWave5(b);
        OnModelCreatingEnterpriseClosure(b);
        OnModelCreatingMasterCatalog(b);
        OnModelCreatingNetworkProvisioning(b);
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }

    /// <summary>Việc nền hoặc link công khai có mã bí mật: ghi thay cho đúng tổ chức sở hữu bản ghi vừa đọc.</summary>
    public void ActAs(Guid orgId) => _orgId = _tenant.OrgId = orgId;

    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _tenant.OrgId;   // không nhận mã tổ chức từ thân yêu cầu
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId).IsModified) e.Entity.OrgId = e.Property(x => x.OrgId).OriginalValue;
    }
}
