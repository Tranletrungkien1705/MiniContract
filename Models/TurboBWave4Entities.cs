namespace MiniContract.Models;

// ═══════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 4 — 12 MÀN CHUA_CO:
// Home (About, Contact)
// Mst_Customer (AdditionalInformation, MainInformation, Modals)
// Mst_Product (GetBOM, ProductOtherInformation)
// Mst_Channel (Mst_Channel_Info)
// EmailContent (GuiDoiTac, GuiOTP, KetThucHD)
// ESign (Notification)
// ═══════════════════════════════════════════════════════════════════════

// ── Trường động bổ sung của Khách hàng (port 1:1 Customer_DynamicField.cs) ──
public class CustomerDynamicField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn
    public string? NetworkID { get; set; }                       // Mã mạng
    public string Code { get; set; } = "";                       // Mã trường động (bắt buộc, exact)
    public string Title { get; set; } = "";                      // Tên hiển thị trường động
    public int ControlType { get; set; } = 1;                    // 0=Default, 1=TextBox, 3=Select
    public int DataType { get; set; } = 1;                       // 1=String, 2=Int, 3=Double, 4=Bool, 5=DateTime, 6=Date
    public string? DefaultValue { get; set; }                    // Giá trị mặc định
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── Hồ sơ mở rộng Khách hàng đủ 100% cột nguồn Mst_Customer.cs ─────────
// (Tách bảng riêng để tránh xung đột Entities.cs khi merge về master)
public class CustomerExtendedInfo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CustomerId { get; set; }                          // FK tới Customers.Id
    public string CustomerCodeSys { get; set; } = "";            // Mã KH hệ thống (exact)
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:13)
    public string? CustomerSourceNameActual { get; set; }        // Tên nguồn thực tế V20/V30 (:20)
    public string? CustomerAvatarName { get; set; }              // Tên file avatar (:30)
    public string? CustomerAvatarSpec { get; set; }              // Định dạng/MIME avatar (:31)
    public bool FlagCustomerAvatarPath { get; set; }             // Cờ dùng đường dẫn avatar (:32)
    public string? CustomerAvatarPath { get; set; }              // Đường dẫn/base64 avatar (:33)
    public string? GovIDCardDate { get; set; }                   // Ngày cấp giấy tờ (:39)
    public string? GovIDCardPlace { get; set; }                  // Nơi cấp giấy tờ (:40)
    public string? ListOfCustDynamicFieldValue { get; set; }     // JSON dictionary giá trị trường động (:58)
    public string? GLN { get; set; }                             // Mã địa điểm toàn cầu GLN (:71)
    public string? Coordinates { get; set; }                     // Tọa độ GPS (:73)
    public string? Network_NNTFullName { get; set; }             // Tên chi nhánh tạo (:77)
    public string? SolutionCode { get; set; }                    // Mã giải pháp (:88)
    public string? FunctionActionType { get; set; }              // Loại action (:89)
    public string? CodeGuid { get; set; }                        // CodeGuid đồng bộ (:91)
    public DateTime? DTimeUsed { get; set; }                     // Thời điểm sử dụng gần nhất (:65)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:74)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:75)
}

// ── Thành phần BOM của hàng hóa Combo/Sản xuất (port 1:1 Prd_BOM.cs) ──
public class PrdBom : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức thành phần (:11)
    public string ProductCode { get; set; } = "";                // Mã hàng thành phần hệ thống (:12)
    public string? NetworkID { get; set; }                       // Mã mạng (:13)
    public string? OrgIDParent { get; set; }                     // Mã tổ chức hàng cha (:14)
    public string ProductCodeParent { get; set; } = "";          // Mã hàng cha (Combo/BOM) (:15)
    public decimal Qty { get; set; } = 1m;                       // Số lượng cấu thành (:16)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:17)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:18)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:19)
    public string? mp_ProductCode { get; set; }                  // Mã hàng thành phần join Mst_Product (:21)
    public string? mp_ProductName { get; set; }                  // Tên hàng thành phần (:23)
    public decimal mp_UPBuy { get; set; }                        // Giá mua thành phần (:25)
    public decimal mp_UPSell { get; set; }                       // Giá bán thành phần (:27)
    public string? mp_ProductCodeUser { get; set; }              // Mã hiển thị người dùng (:28)
}

// ── Nhật ký render/gửi mẫu EmailContent (GuiDoiTac, GuiOTP, KetThucHD) ──
public class EmailContentDispatchLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TemplateType { get; set; } = "GuiDoiTac";      // GuiDoiTac | GuiOTP | KetThucHD
    public string ContractCode { get; set; } = "";               // Mã hợp đồng
    public string? ContractNo { get; set; }                      // Số hợp đồng
    public string? CustomerName { get; set; }                    // Tên khách hàng / đối tác (${{customername}})
    public string? RecipientEmail { get; set; }                  // Email người nhận
    public string? Subject { get; set; }                         // Tiêu đề email
    public string? LinkUrl { get; set; }                         // Link ký xác nhận (${{link}})
    public string? OtpCode { get; set; }                         // Mã OTP (${{otpcode}})
    public string? FinishCustomerName { get; set; }              // Bên đề nghị kết thúc (${{finishcustomername}})
    public string? NNTFullName { get; set; }                     // Tên đơn vị tạo HĐ
    public string? UserNameCreate { get; set; }                  // Người liên hệ tạo HĐ
    public string? PhoneNoCreate { get; set; }                   // ĐT liên hệ tạo HĐ
    public string? EMailCreate { get; set; }                     // Email liên hệ tạo HĐ
    public string RenderedHtml { get; set; } = "";               // HTML nội dung đã bind biến
    public string DispatchStatus { get; set; } = "PREVIEW";      // PREVIEW | SENT
    public string? CreateBy { get; set; }                        // Người thực hiện
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Thời điểm tạo/gửi
}

// ── Thông báo kết quả phiên ký ESign (port 1:1 ESign/Notification.cshtml) ──
public class ESignNotificationRecord : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? ContractCode { get; set; }                    // Mã hợp đồng liên quan
    public string? PartyCode { get; set; }                       // Mã bên ký
    public string? UserToken { get; set; }                       // Token phiên ký
    public string MessageCode { get; set; } = "session-expired"; // error-signer-not-valid | session-expired | info
    public string MessageText { get; set; } = "";                // Thông điệp chính hiển thị
    public string? SubMessageText { get; set; }                  // Thông điệp phụ
    public string Severity { get; set; } = "warning";            // error | warning | info | success
    public bool IsResolved { get; set; }                         // Đã xử lý/đóng thông báo
    public string? CreateBy { get; set; }                        // Người ghi nhận
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Thời gian ghi nhận
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── Yêu cầu liên hệ từ trang Home/Contact.cshtml ───────────────────────
public class HomeContactInquiry : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string FullName { get; set; } = "";                   // Họ tên người liên hệ
    public string Email { get; set; } = "";                      // Email liên hệ
    public string? Phone { get; set; }                           // Số điện thoại
    public string Subject { get; set; } = "";                    // Chủ đề liên hệ
    public string Message { get; set; } = "";                    // Nội dung liên hệ
    public string InquiryStatus { get; set; } = "NEW";           // NEW | PROCESSED
    public string? CreateBy { get; set; }                        // Người gửi
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Thời gian gửi
}
