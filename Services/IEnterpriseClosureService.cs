using MiniContract.Models;

namespace MiniContract.Services;

/// <summary>
/// Bộ lọc tìm kiếm tài sản tài liệu trong Kho tài liệu CKFinder.
/// </summary>
public sealed class DocumentAssetFilter
{
    /// <summary>Từ khóa tìm theo mã tài liệu, tên tệp hoặc mô tả.</summary>
    public string? Keyword { get; set; }

    /// <summary>Thư mục lọc (/HopDong, /MauHopDong, /PhuLuc, /ChungThuSo).</summary>
    public string? FolderPath { get; set; }

    /// <summary>Loại liên kết (CONTRACT | TEMPLATE | ANNEX | CERT).</summary>
    public string? RefType { get; set; }

    /// <summary>Chỉ số trang (bắt đầu từ 0).</summary>
    public int Page { get; set; } = 0;

    /// <summary>Số bản ghi mỗi trang.</summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Dữ liệu đầu vào tạo mới / cập nhật tài liệu trong Kho tài liệu CKFinder.
/// </summary>
public sealed class DocumentAssetInput
{
    /// <summary>Mã tài liệu (để trống khi tạo mới để hệ thống tự sinh).</summary>
    public string? AssetCode { get; set; }

    /// <summary>Thư mục lưu trữ trong CKFinder.</summary>
    public string? FolderPath { get; set; }

    /// <summary>Tên tệp hiển thị.</summary>
    public string FileName { get; set; } = "";

    /// <summary>Đường dẫn hoặc URL tệp.</summary>
    public string? FileUrl { get; set; }

    /// <summary>Định dạng MIME.</summary>
    public string? MimeType { get; set; }

    /// <summary>Kích thước tệp (byte).</summary>
    public long SizeBytes { get; set; }

    /// <summary>Mã hợp đồng / mẫu hợp đồng liên kết.</summary>
    public string? RefContractCode { get; set; }

    /// <summary>Loại liên kết: CONTRACT | TEMPLATE | ANNEX | CERT.</summary>
    public string? RefType { get; set; }

    /// <summary>Mô tả chi tiết tài liệu.</summary>
    public string? Description { get; set; }

    /// <summary>Cho phép đối tác xem công khai.</summary>
    public bool FlagPublic { get; set; } = true;

    /// <summary>Người thực hiện.</summary>
    public string? Actor { get; set; }
}

/// <summary>
/// Dữ liệu đầu vào chạy kiểm thử ký số (SignTest / SignScripts_bk).
/// </summary>
public sealed class ESignDiagnosticInput
{
    /// <summary>Chế độ kiểm thử: DIGITAL | ELECTRONIC | SHORT | REMOTE_CA | SERVER_HSM.</summary>
    public string TestMode { get; set; } = "DIGITAL";

    /// <summary>Mã hợp đồng dùng kiểm thử (tùy chọn).</summary>
    public string? ContractCode { get; set; }

    /// <summary>Số serial chứng thư số kiểm tra (tùy chọn).</summary>
    public string? SerialNumber { get; set; }

    /// <summary>Mã số thuế đơn vị ký.</summary>
    public string? CertTaxCode { get; set; }

    /// <summary>Người thực hiện.</summary>
    public string? Actor { get; set; }
}

/// <summary>
/// Dữ liệu đầu vào khởi tạo phiên xử lý ký số (FrmProsessing).
/// </summary>
public sealed class ESignProcessingJobInput
{
    /// <summary>Mã hợp đồng cần ký.</summary>
    public string ContractCode { get; set; } = "";

    /// <summary>Tên tệp PDF.</summary>
    public string? FileName { get; set; }

    /// <summary>Phương thức ký: USBTOKEN | SERVER | REMOTE.</summary>
    public string SignType { get; set; } = "USBTOKEN";

    /// <summary>Phần trăm tiến độ khởi tạo (0..100).</summary>
    public int ProgressPercent { get; set; } = 100;

    /// <summary>Nhãn phần trăm hiển thị.</summary>
    public string? PercentageLabel { get; set; }

    /// <summary>Chủ thể chứng thư số.</summary>
    public string? CertSubject { get; set; }

    /// <summary>Số serial chứng thư.</summary>
    public string? SerialNumberCA { get; set; }
}

/// <summary>
/// Dữ liệu phân tích tổng quan điều hành cho Dashboard Thương mại.
/// </summary>
public sealed class ExecutiveAnalyticsDto
{
    /// <summary>Phân bổ số lượng và giá trị hợp đồng theo loại hợp đồng.</summary>
    public List<ChartSeriesItemDto> ByType { get; set; } = [];

    /// <summary>Xu hướng hợp đồng theo tháng gần nhất.</summary>
    public List<ChartSeriesItemDto> ByMonth { get; set; } = [];

    /// <summary>Tỷ trọng hợp đồng theo trạng thái (Nháp, Đã gửi, Ký một phần, Hoàn tất, Đã hủy).</summary>
    public List<StatusSliceDto> ByStatus { get; set; } = [];

    /// <summary>Hộp thư hợp đồng đang chờ ký xử lý.</summary>
    public List<PendingSignInboxItemDto> PendingInbox { get; set; } = [];
}

/// <summary>Mục dữ liệu biểu đồ cột SVG.</summary>
public sealed record ChartSeriesItemDto(string Label, int Value, decimal Amount, string? Color = null);

/// <summary>Mục dữ liệu biểu đồ tròn Donut SVG.</summary>
public sealed record StatusSliceDto(string Key, string Label, int Value, string Color);

/// <summary>Mục hợp đồng chờ ký trong hộp thư điều hành.</summary>
public sealed record PendingSignInboxItemDto(
    int ContractId,
    string Code,
    string? ContractNo,
    string Title,
    string StatusText,
    int SignedParties,
    int TotalParties,
    decimal Value,
    string CurrencyCode,
    string SignType,
    DateTime CreatedAt);

/// <summary>
/// Báo cáo sức khỏe nhanh hệ thống (port 1:1 Igoss Home/s.cshtml).
/// </summary>
public sealed record SystemHealthSnapshotDto(
    string Status,
    string DatabaseEngine,
    Guid TenantOrgId,
    int ContractsCount,
    int CustomersCount,
    int TemplatesCount,
    int DocumentsCount,
    int ProcessingJobsCount,
    DateTime ServerTimeUtc);

/// <summary>
/// Giao diện dịch vụ nghiệp vụ đóng 100% phạm vi 2020.6.QContract &amp; phân tích điều hành.
/// </summary>
public interface IEnterpriseClosureService
{
    /// <summary>Truy vấn danh sách tài liệu trong Kho CKFinder có phân trang và lọc thư mục.</summary>
    Task<PagedResult<ContractDocumentAsset>> SearchDocumentsAsync(DocumentAssetFilter filter);

    /// <summary>Lấy danh sách thư mục và số lượng tệp trong Kho tài liệu CKFinder.</summary>
    Task<List<(string FolderPath, int Count)>> GetDocumentFoldersAsync();

    /// <summary>Tạo mới hoặc cập nhật tài liệu trong Kho tài liệu CKFinder.</summary>
    Task<(bool ok, string msg, ContractDocumentAsset? data)> UpsertDocumentAsync(int? id, DocumentAssetInput input);

    /// <summary>Xóa mềm hoặc xóa tài liệu khỏi Kho tài liệu CKFinder.</summary>
    Task<(bool ok, string msg)> DeleteDocumentAsync(int id);

    /// <summary>Lấy danh sách phiên xử lý ký số (FrmProsessing).</summary>
    Task<List<ESignProcessingJob>> ListProcessingJobsAsync(string? contractCode = null);

    /// <summary>Tạo mới hoặc cập nhật tiến độ một phiên xử lý ký số (FrmProsessing.getValue).</summary>
    Task<(bool ok, string msg, ESignProcessingJob? data)> UpsertProcessingJobAsync(int? id, ESignProcessingJobInput input);

    /// <summary>Lấy lịch sử kiểm thử ký số (SignTest).</summary>
    Task<List<ESignDiagnosticLog>> ListDiagnosticLogsAsync(int take = 30);

    /// <summary>Thực thi một phiên kiểm thử ký số &amp; chứng thư số (SignTest / SignScripts_bk).</summary>
    Task<(bool ok, string msg, ESignDiagnosticLog data)> RunDiagnosticTestAsync(ESignDiagnosticInput input);

    /// <summary>Tổng hợp dữ liệu biểu đồ phân tích điều hành và hộp thư chờ ký cho Dashboard.</summary>
    Task<ExecutiveAnalyticsDto> GetExecutiveAnalyticsAsync();

    /// <summary>Trả về ảnh chụp trạng thái nhanh hệ thống (s.cshtml).</summary>
    Task<SystemHealthSnapshotDto> GetSystemHealthSnapshotAsync();
}
