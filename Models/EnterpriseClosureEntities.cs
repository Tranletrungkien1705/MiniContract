namespace MiniContract.Models;

/// <summary>
/// Tài sản tài liệu / tệp hợp đồng trong Kho tài liệu CKFinder
/// (port 1:1 Content/plugin/ckfinder/core/connector/aspx/connector.aspx, popup.aspx, popups.aspx, standalone.aspx).
/// </summary>
public class ContractDocumentAsset : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }

    /// <summary>Định danh tổ chức thuê bao (multi-tenant).</summary>
    public Guid OrgId { get; set; }

    /// <summary>Mã tài liệu duy nhất trong kho (VD: DOC-2026-0001).</summary>
    public string AssetCode { get; set; } = "";

    /// <summary>Thư mục phân loại trong CKFinder (VD: /HopDong, /MauHopDong, /PhuLuc, /ChungThuSo).</summary>
    public string FolderPath { get; set; } = "/HopDong";

    /// <summary>Tên tệp hiển thị (VD: HD-2026-0001.pdf).</summary>
    public string FileName { get; set; } = "";

    /// <summary>Đường dẫn tương đối hoặc URL tải tệp.</summary>
    public string FileUrl { get; set; } = "";

    /// <summary>Định dạng MIME (application/pdf, application/vnd.openxmlformats-officedocument.wordprocessingml.document, image/png).</summary>
    public string MimeType { get; set; } = "application/pdf";

    /// <summary>Kích thước tệp tính bằng byte.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Mã hợp đồng hoặc mã mẫu hợp đồng liên kết (nếu có).</summary>
    public string? RefContractCode { get; set; }

    /// <summary>Loại liên kết: CONTRACT | TEMPLATE | ANNEX | CERT.</summary>
    public string RefType { get; set; } = "CONTRACT";

    /// <summary>Mô tả nội dung tài liệu.</summary>
    public string? Description { get; set; }

    /// <summary>Cờ công khai cho đối tác ký xem được.</summary>
    public bool FlagPublic { get; set; } = true;

    /// <summary>Cờ trạng thái hoạt động.</summary>
    public bool FlagActive { get; set; } = true;

    /// <summary>Người tạo / tải lên.</summary>
    public string? CreateBy { get; set; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Người cập nhật cuối.</summary>
    public string? LUBy { get; set; }

    /// <summary>Thời điểm cập nhật cuối.</summary>
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Tiến trình xử lý ký số / ký hàng loạt từ ứng dụng ESign Desktop &amp; Web
/// (port 1:1 ESign/idn.ESign/idn.ESign.Application/FrmProsessing.cs).
/// </summary>
public class ESignProcessingJob : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }

    /// <summary>Định danh tổ chức thuê bao.</summary>
    public Guid OrgId { get; set; }

    /// <summary>Mã phiên xử lý ký số (VD: JOB-ESIGN-2026001).</summary>
    public string JobCode { get; set; } = "";

    /// <summary>Mã tra cứu hợp đồng đang ký.</summary>
    public string ContractCode { get; set; } = "";

    /// <summary>Tên tệp PDF đầu vào/đầu ra.</summary>
    public string FileName { get; set; } = "";

    /// <summary>Phương thức ký: USBTOKEN | SERVER | REMOTE.</summary>
    public string SignType { get; set; } = "USBTOKEN";

    /// <summary>Phần trăm tiến độ (0..100) tương ứng ProgressBar trong FrmProsessing.</summary>
    public int ProgressPercent { get; set; }

    /// <summary>Nhãn tiến độ hiển thị (VD: "75% — Đang đóng dấu thời gian TSA").</summary>
    public string PercentageLabel { get; set; } = "0% — Khởi tạo";

    /// <summary>Trạng thái phiên: Pending | Running | Completed | Failed.</summary>
    public string Status { get; set; } = "Completed";

    /// <summary>Chủ thể chứng thư số sử dụng.</summary>
    public string? CertSubject { get; set; }

    /// <summary>Số serial chứng thư số.</summary>
    public string? SerialNumberCA { get; set; }

    /// <summary>Thông điệp chi tiết hoặc lỗi nếu có.</summary>
    public string? ResultMessage { get; set; }

    /// <summary>Thời điểm bắt đầu.</summary>
    public DateTime StartedAt { get; set; } = DateTime.Now;

    /// <summary>Thời điểm hoàn tất.</summary>
    public DateTime? CompletedAt { get; set; }
}

/// <summary>
/// Nhật ký kiểm thử ký số &amp; chứng thư số (port 1:1 Contract_Contract/SignTest.cshtml, SignScripts_bk.cshtml, Sign - Copy.cshtml).
/// </summary>
public class ESignDiagnosticLog : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }

    /// <summary>Định danh tổ chức thuê bao.</summary>
    public Guid OrgId { get; set; }

    /// <summary>Mã phiên kiểm thử ký số.</summary>
    public string TestCode { get; set; } = "";

    /// <summary>Chế độ kiểm thử: DIGITAL | ELECTRONIC | SHORT | REMOTE_CA | SERVER_HSM.</summary>
    public string TestMode { get; set; } = "DIGITAL";

    /// <summary>Mã hợp đồng dùng để kiểm thử.</summary>
    public string? ContractCode { get; set; }

    /// <summary>Chủ thể chứng thư số (Subject CN).</summary>
    public string? CertSubjectCN { get; set; }

    /// <summary>Mã số thuế trong chứng thư số.</summary>
    public string? CertTaxCode { get; set; }

    /// <summary>Số serial chứng thư số.</summary>
    public string? SerialNumber { get; set; }

    /// <summary>Nhà cung cấp chứng thư (VNPT-CA, Viettel-CA, BKAV-CA, FPT-CA).</summary>
    public string? IssuerCN { get; set; }

    /// <summary>Thời gian thực thi tính bằng mili-giây.</summary>
    public int LatencyMs { get; set; }

    /// <summary>Kết quả kiểm thử thành công hay thất bại.</summary>
    public bool Success { get; set; } = true;

    /// <summary>Nội dung kết quả chi tiết.</summary>
    public string Message { get; set; } = "Kiểm tra chứng thư và ký thử hợp lệ";

    /// <summary>Người thực hiện kiểm thử.</summary>
    public string? ExecutedBy { get; set; }

    /// <summary>Thời điểm thực hiện.</summary>
    public DateTime ExecutedAt { get; set; } = DateTime.Now;
}
