using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Phần mở rộng DbContext cho 14 màn hình Enterprise Closure (Kho tài liệu CKFinder, ESign Processing &amp; Diagnostic).
/// </summary>
public partial class AppDbContext
{
    /// <summary>Kho tài liệu hợp đồng &amp; mẫu hợp đồng (CKFinder).</summary>
    public DbSet<ContractDocumentAsset> ContractDocumentAssets => Set<ContractDocumentAsset>();

    /// <summary>Hàng đợi / lịch sử tiến trình ký số (FrmProsessing).</summary>
    public DbSet<ESignProcessingJob> ESignProcessingJobs => Set<ESignProcessingJob>();

    /// <summary>Nhật ký kiểm thử chứng thư số &amp; ký thử (SignTest / SignScripts_bk).</summary>
    public DbSet<ESignDiagnosticLog> ESignDiagnosticLogs => Set<ESignDiagnosticLog>();

    /// <summary>
    /// Cấu hình ánh xạ bảng, chỉ mục duy nhất và bộ lọc đa tenant cho các thực thể Enterprise Closure.
    /// </summary>
    private void OnModelCreatingEnterpriseClosure(ModelBuilder b)
    {
        b.Entity<ContractDocumentAsset>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AssetCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ESignProcessingJob>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.JobCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<ESignDiagnosticLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TestCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
