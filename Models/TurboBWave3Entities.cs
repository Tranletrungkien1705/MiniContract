namespace MiniContract.Models;

// ═══════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 3 — 12 MÀN CHUA_CO:
// Sys_User (ChangePassword, ShowPopupChangePassword, ShowPopupChangePasswordCheckOld, StopService)
// Dashboard (DashboardLicense, DashboardSummary)
// Notification (Setting)
// Mst_Product (SearchProduct, BindDataOrd_Ord_OrderPO)
// Mst_Customer (BindDataZaloCustomerInfo)
// ESign (CustomerSign, ShowModalPopupPartySign_QRCode)
// ═══════════════════════════════════════════════════════════════════════

// ── Yêu cầu ngừng sử dụng dịch vụ của người dùng (port 1:1 Sys_User/StopService.cshtml) ──
public class SysUserStopService : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string UserCode { get; set; } = "";                   // Mã người dùng yêu cầu ngừng dịch vụ
    public string? MST { get; set; }                             // Mã số thuế đơn vị
    public string? UserName { get; set; }                        // Họ tên người dùng
    public string ServiceStopReason { get; set; } = "1";         // Lý do ngừng: 1..4 (4 = Lý do khác bắt buộc nhập chi tiết)
    public string? ServiceStopDetails { get; set; }              // Chi tiết lý do (bắt buộc khi ServiceStopReason == "4")
    public string RequestStatus { get; set; } = "DRAFT";         // DRAFT / SIGNED / SUBMITTED / CANCELLED
    public string? SignData { get; set; }                        // Chữ ký / xác nhận ký số
    public string? SignedBy { get; set; }                        // Người ký xác nhận
    public DateTime? SignedAt { get; set; }                      // Thời gian ký
    public DateTime? SubmittedAt { get; set; }                   // Thời gian gửi ngừng dịch vụ
    public string? Remark { get; set; }                          // Ghi chú thêm
    public string? CreateBy { get; set; }                        // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Thời gian tạo
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── License hợp đồng điện tử (port 1:1 Invoice_license.cs + OS_Inos_OrgLicense.cs) ──
public class InvoiceLicense : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string MST { get; set; } = "";                        // Mã số thuế đơn vị (Invoice_license:11)
    public string? NetworkID { get; set; }                       // NetworkID (Invoice_license:13)
    public string? PackageId { get; set; }                       // Mã gói license (OS_Inos_OrgLicense:13)
    public decimal TotalQty { get; set; }                        // SL đã mua (Invoice_license:15)
    public decimal TotalQtyIssued { get; set; }                  // SL đã phát hành (Invoice_license:17)
    public decimal TotalQtyUsed { get; set; }                    // SL đã sử dụng (Invoice_license:19)
    public decimal TotalQtyCancel { get; set; }                  // SL đã hủy (Invoice_license:29)
    public decimal Qty { get; set; }                             // SL gói hiện tại (Invoice_license:27)
    public decimal QtyRemain { get; set; }                       // SL còn lại = TotalQtyIssued - TotalQtyUsed - TotalQtyCancel (:30)
    public DateTime? StartDate { get; set; }                     // Ngày hiệu lực (OS_Inos_OrgLicense:14)
    public DateTime? EndDate { get; set; }                       // Ngày hết hạn (OS_Inos_OrgLicense:15)
    public string? LicStatus { get; set; } = "ACTIVE";           // Trạng thái gói (OS_Inos_OrgLicense:16)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (Invoice_license:21)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:23)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:25)
}

// ── Báo cáo Dashboard tổng hợp hợp đồng (port 1:1 Rpt_ContractForDashboard.cs — đủ 8 cột nguồn) ──
public class RptContractForDashboard : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string MST { get; set; } = "";                        // Mã số thuế (:11)
    public string ReportType { get; set; } = "";                 // ContractPending / ContractCreateDate / ContractDateInDay / Week / Month / Year (:12)
    public decimal TotalValExchange { get; set; }                // Tổng giá trị quy đổi (:13)
    public decimal TotalQtyContract { get; set; }                // Tổng số hợp đồng (:14)
    public decimal TotalQty { get; set; }                        // Tổng SL license đã mua (:15)
    public decimal TotalQtyIssued { get; set; }                  // SL license đã phát hành
    public decimal TotalQtyUsed { get; set; }                    // SL license đã sử dụng (:16)
    public decimal TotalQtyCancel { get; set; }                  // SL đã hủy (:17)
    public decimal QtyRemain { get; set; }                       // SL còn lại = TotalQtyIssued - TotalQtyUsed - TotalQtyCancel (:18)
    public DateTime SnapshotDate { get; set; } = DateTime.UtcNow;
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

// ── Cấu hình thông báo người dùng (port 1:1 Notification/Setting.cshtml — NotificationSetting) ──
public class NotificationSettingRecord : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public long UserId { get; set; }                             // UserId Inos
    public string UserCode { get; set; } = "";                   // Mã người dùng
    public string? NetworkId { get; set; }                       // NetworkId
    public bool Sound { get; set; } = true;                      // Bật âm thanh thông báo
    public bool Popup { get; set; } = true;                      // Bật popup thông báo
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }

    public List<NotificationSettingItemRecord> Items { get; set; } = [];
}

// ── Chi tiết mục cấu hình thông báo (NotificationSettingItem) ──
public class NotificationSettingItemRecord : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NotificationSettingId { get; set; }               // FK tới NotificationSettingRecord
    public string UserCode { get; set; } = "";                   // Mã người dùng
    public string SolutionCode { get; set; } = "";               // Mã phân hệ (QCONTRACT, ESIGN, System...)
    public string SolutionName { get; set; } = "";               // Tên phân hệ hiển thị
    public string? TypeCode { get; set; }                        // Mã loại thông báo
    public string? Description { get; set; }                     // Mô tả chi tiết
    public bool Enable { get; set; } = true;                     // Bật/tắt nhận thông báo
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }

    public NotificationSettingRecord NotificationSetting { get; set; } = null!;
}

// ── Đơn đặt hàng đại lý (port 1:1 BindDataOrd_Ord_OrderPO.cshtml — Ord_Ord_OrderPO 23 cột) ──
public class OrdOrderPO : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderPONo { get; set; } = "";                  // Số đơn hàng PO
    public string? AreaCode { get; set; }                        // Mã vùng thị trường
    public string? AreaName { get; set; }                        // Tên vùng thị trường
    public string? DealerCode { get; set; }                      // Mã đại lý
    public string? mdls_DealerSubName { get; set; }              // Tên đại lý hiển thị (:147)
    public string? CustomerCode { get; set; }                    // Mã khách hàng
    public string? ProductCode { get; set; }                     // Mã hàng hóa chính
    public string? ProductName { get; set; }                     // Tên hàng hóa chính
    public decimal TotalValOrdActual { get; set; }               // Tổng tiền đơn hàng (:84)
    public decimal TotalValDiscountActual { get; set; }          // Tiền chiết khấu (:89)
    public decimal TotalPriceAfterDiscount { get; set; }         // TT sau CK = TotalValOrdActual - TotalValDiscountActual (:99)
    public decimal TotalValPaid { get; set; }                    // TT đã trả (:94)
    public decimal TotalValRemain { get; set; }                  // TT còn lại = Math.Round(TotalPriceAfterDiscount - TotalValPaid) (:104)
    public string OrdStatus { get; set; } = "PENDING";           // PENDING / APPROVE / DELIVERY / FINISH / CANCEL (:161-180)
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;   // Ngày lập đơn
    public string? Remark { get; set; }                          // Ghi chú
    public string? CreateBy { get; set; }                        // Người tạo
    public string? ApprovedBy { get; set; }                      // Người duyệt
    public DateTime? ApprovedDTimeUTC { get; set; }              // Thời gian duyệt
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// ── Thông tin người dùng Zalo OA (port 1:1 BindDataZaloCustomerInfo.cshtml — ZL_User) ──
public class ZaloCustomerInfo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ZaloOAID { get; set; } = "";                   // Zalo OA ID
    public string user_id { get; set; } = "";                    // Zalo User ID (ZL_User:12)
    public string display_name { get; set; } = "";               // Họ tên hiển thị trên Zalo (ZL_User:16)
    public string? user_gender { get; set; }                     // Giới tính (ZL_User:13)
    public string? user_id_by_app { get; set; }                  // User ID theo App (ZL_User:14)
    public string? avatar { get; set; }                          // URL ảnh đại diện (ZL_User:15)
    public string? PhoneNo { get; set; }                         // Số điện thoại đối chiếu
    public string? CustomerCodeSys { get; set; }                 // Mã KH hệ thống đã liên kết
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

// ── Lưu mã OTP & QR xác thực ký bên đối tác (port 1:1 Contract_ContractVerifyOtp.cs — đủ 9 cột nguồn) ──
public class ContractVerifyOtp : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public long OtpID { get; set; }                              // Auto ID (:11)
    public string OtpCode { get; set; } = "";                    // Mã OTP 6 ký tự hex/số (:13)
    public string ContractCode { get; set; } = "";               // Mã hợp đồng (:15)
    public string UserCodeSign { get; set; } = "";               // Mã người ký (:17)
    public string? PartyCode { get; set; }                       // Mã bên đối tác
    public string ChannelType { get; set; } = "EMAIL";           // Kênh gửi OTP (EMAIL / SMS / ZALO)
    public string? Recipient { get; set; }                       // Email / SĐT nhận OTP
    public string? QRCodePayload { get; set; }                   // Chuỗi QR Code phiên ký OTP
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow; // Thời gian bắt đầu gửi OTP (:19)
    public DateTime EndDate { get; set; }                        // Thời gian kết thúc OTP (:21)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:22)
    public DateTime? VerifiedAt { get; set; }                    // Thời gian xác thực thành công
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:24)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:26)
}
