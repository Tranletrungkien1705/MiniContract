namespace MiniContract.Models;

// ═══════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 1 — CẤU HÌNH KÊNH GỬI, MẪU GỬI, CẤU HÌNH SỐ THẬP PHÂN & PHÂN QUYỀN
// Port 1:1 từ 2020.6.QContract/Dev/V10
// ═══════════════════════════════════════════════════════════════════════

// ── Cấu hình kênh gửi mặc định (port 1:1 Mst_Channel.cs) ─────────────
public class ChannelConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:11)
    public string? NetworkID { get; set; }                       // Mã mạng (:12)
    public string? ChannelTypeContract { get; set; } = "EMAIL";  // Kênh gửi hợp đồng mặc định: EMAIL/SMS/ZALO (:13)
    public string? ChannelTypeOTP { get; set; } = "EMAIL";       // Kênh gửi OTP mặc định: EMAIL/SMS/ZALO (:14)
    public string? ChannelTypeAccessKey { get; set; } = "EMAIL"; // Kênh gửi AccessKey mặc định (:15)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:16)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:18)
}

// ── Cấu hình kênh Email (port 1:1 Mst_ChannelEmail.cs) ─────────────────
public class ChannelEmailConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:11)
    public string? SubFormCodeEmailContract { get; set; }        // Mã mẫu nội dung gửi ký HĐ/TL (:12)
    public string? SubFormCodeEmailOTP { get; set; }             // Mã mẫu nội dung gửi OTP (:13)
    public string? SubFormCodeEmailAccessKey { get; set; }       // Mã mẫu nội dung gửi AccessKey (:14)
    public string? MailFrom { get; set; }                        // Email gửi đi (:15)
    public string? APIsSendMail { get; set; }                    // Địa chỉ API gửi mail (:16)
    public string? ApiKeySendMail { get; set; }                  // API Key gửi mail (:17)
    public string? SolutionCodeSendMail { get; set; }            // Mã giải pháp gửi mail (:18)
    public string? DisplayNameMailFrom { get; set; }             // Tên hiển thị người gửi (:19)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:20)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:21)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:22)
}

// ── Cấu hình kênh SMS (port 1:1 Mst_ChannelSMS.cs) ─────────────────────
public class ChannelSmsConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:11)
    public string? SubFormCodeContractSMS { get; set; }          // Mã mẫu nội dung gửi ký HĐ/TL (:12)
    public string? SubFormCodeSMSOTP { get; set; }               // Mã mẫu nội dung gửi OTP (:13)
    public string? SubFormCodeSMSAccessKey { get; set; }         // Mã mẫu nội dung gửi AccessKey (:14)
    public string? SMSBrandName { get; set; }                    // Brandname gửi SMS (:15)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:16)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:18)
}

// ── Cấu hình kênh Zalo OA / ZNS (port 1:1 Mst_ChannelZalo.cs) ──────────
public class ChannelZaloConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:11)
    public string? SubFormCodeContractZaloUserId { get; set; }   // Mã mẫu gửi ký HĐ/TL qua ZaloUserId (:12)
    public string? SubFormCodeContractPhone { get; set; }        // Mã mẫu gửi ký HĐ/TL qua SĐT (:13)
    public string? SubFormCodeOTP { get; set; }                  // Mã mẫu gửi OTP (SĐT) (:14)
    public string? SubFormCodeAccessKeyZaloUserId { get; set; }  // Mã mẫu gửi AccessKey qua ZaloUserId (:15)
    public string? SubFormCodeAccessKeyPhone { get; set; }       // Mã mẫu gửi AccessKey qua SĐT (:16)
    public string? AppID { get; set; }                           // Zalo App ID (:17)
    public string? ZaloOAID { get; set; }                        // Zalo OA ID (:18)
    public string? RefreshToken { get; set; }                    // Refresh Token Zalo OA (:19)
    public string? AccessToken { get; set; }                     // Access Token Zalo OA (:20)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:21)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:22)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:23)
    public bool FlagIsCustomApp { get; set; }                    // Cờ dùng app tùy biến (:24)
    public bool FlagIsConnect { get; set; }                      // Cờ trạng thái kết nối OA (:25)
    public string? AccessCode { get; set; }                      // Mã truy cập OAuth (:26)
    public string? AppSecret { get; set; }                       // App Secret Zalo (:27)
    public string? AccessCodeVerify { get; set; }                // Mã xác thực PKCE (:28)
    public string? moa_OAID { get; set; }                        // OA ID hiển thị (:29)
    public string? moa_OAName { get; set; }                      // Tên OA hiển thị (:30)
    public string? moa_OAAvatar { get; set; }                    // Logo/Avatar OA hiển thị (:31)
}

// ── Nhóm cấu hình hiển thị số thập phân (port 1:1 Mst_ColumnConfigGroup.cs) ──
public class ColumnConfigGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ColumnConfigGrpCode { get; set; } = "";        // Mã nhóm cấu hình (:11)
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:12)
    public string? NetworkID { get; set; }                       // Mã mạng (:13)
    public string ColumnGrpName { get; set; } = "";              // Tên nhóm cấu hình (:14)
    public int ColumnGrpFormat { get; set; }                     // Số chữ số phần thập phân (:15)
    public string? ColumnGrpDesc { get; set; }                   // Mô tả nhóm cấu hình (:16)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:17)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:18)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:19)
}

// ── Mẫu nội dung gửi (port 1:1 Mst_SubmissionForm.cs) ──────────────────
public class SubmissionForm : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string SubFormCode { get; set; } = "";                // Mã mẫu nội dung gửi (:11)
    public string SubFormName { get; set; } = "";                // Tên mẫu nội dung gửi (:12)
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:13)
    public string ChannelType { get; set; } = "EMAIL";           // Kênh gửi: EMAIL / SMS / ZALO (:14)
    public string BulletinType { get; set; } = "CONTRACT";       // Loại bản tin: CONTRACT / OTP (:15)
    public string? IDZNS { get; set; }                           // ID mẫu ZNS Zalo (null nếu mẫu thường) (:16)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:17)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:18)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:20)

    public List<SubmissionFormMessage> Messages { get; set; } = [];
    public List<SubmissionFormZns> ZnsParams { get; set; } = [];
}

// ── Nội dung mẫu Email/SMS/Zalo thường (port 1:1 Mst_SubmissionFormMessage.cs) ──
public class SubmissionFormMessage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SubmissionFormId { get; set; }                    // FK tới SubmissionForm
    public SubmissionForm? SubmissionForm { get; set; }
    public string SubFormCode { get; set; } = "";                // Mã mẫu (:11)
    public string? Message { get; set; }                         // Nội dung mẫu (:12)
    public string? SubTitle { get; set; }                        // Tiêu đề mẫu (email) (:13)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:14)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:15)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:16)
}

// ── Mapping tham số mẫu Zalo ZNS (port 1:1 Mst_SubmissionFormZNS.cs) ───
public class SubmissionFormZns : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SubmissionFormId { get; set; }                    // FK tới SubmissionForm
    public SubmissionForm? SubmissionForm { get; set; }
    public string SubFormCode { get; set; } = "";                // Mã mẫu (:11)
    public string ParamContractCodeZNS { get; set; } = "";       // Tham số Zalo ZNS (:12)
    public string? SourceDataType { get; set; }                  // Nguồn dữ liệu: SYS / INPUT (:13)
    public string? ParamContractCode { get; set; }               // Mã tham số hệ thống (:14)
    public string? ParamValue { get; set; }                      // Giá trị nhập tay (:15)
    public string? ParamContractName { get; set; }               // Tên tham số hệ thống (:16)
    public string? ParamContractType { get; set; }               // Loại tham số (:17)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:18)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:19)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:20)
}

// ── Danh mục tham số mẫu gửi hợp đồng (port 1:1 Mst_ParamContractSubmissForm.cs) ──
public class ParamContractSubmissForm : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ParamContractCode { get; set; } = "";          // Mã tham số hệ thống (:11)
    public string ParamContractName { get; set; } = "";          // Tên biến tham số ${...} (:12)
    public string? ParamContractType { get; set; }               // Loại tham số (:13)
    public string? ParamContractDes { get; set; }                // Mô tả tham số (:14)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:15)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:16)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:17)
}

// ── Đối tượng phân quyền Menu/Button/Func (port 1:1 Sys_Object.cs) ─────
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ObjectCode { get; set; } = "";                 // Mã đối tượng MENU / FUNC / BUTTON (:11)
    public string ObjectName { get; set; } = "";                 // Tên / mô tả đối tượng (:13)
    public string? ServiceCode { get; set; }                     // Mã dịch vụ (:15)
    public string ObjectType { get; set; } = "MENU";             // MENU | FUNC | BUTTON (:17)
    public bool FlagExecModal { get; set; }                      // Cờ chạy modal (:19)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:21)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:23)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:25)
}

// ── Gán FUNC vào Menu (port 1:1 Sys_AccessController GetFunction/SaveFuncObjectInMenu) ──
public class SysObjectFunction : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string MenuObjectCode { get; set; } = "";             // Mã Menu (ObjectType = MENU)
    public string FunctionObjectCode { get; set; } = "";         // Mã Function (ObjectType = FUNC)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── Nhóm người dùng (port 1:1 Sys_Group.cs) ─────────────────────────────
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";                  // Mã nhóm người dùng (:11)
    public string GroupName { get; set; } = "";                  // Tên nhóm người dùng (:13)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:15)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:19)
    public string? MST { get; set; }                             // Mã đơn vị / MST (:21)
}

// ── Phân quyền Menu/Button cho nhóm (port 1:1 Sys_Access.cs) ───────────
public class SysAccess : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";                  // Mã nhóm người dùng (:11)
    public string ObjectCode { get; set; } = "";                 // Mã đối tượng phân quyền (:13)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:15)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:17)
    public string? so_ObjectCode { get; set; }                   // Mã đối tượng join Sys_Object (:20)
    public string? so_ObjectName { get; set; }                   // Tên đối tượng join Sys_Object (:22)
    public string? so_ServiceCode { get; set; }                  // Mã dịch vụ join Sys_Object (:24)
    public string? so_ObjectType { get; set; }                   // Loại đối tượng join Sys_Object (:26)
    public bool? so_FlagExecModal { get; set; }                  // Cờ modal join Sys_Object (:28)
    public bool? so_FlagActive { get; set; }                     // Cờ hoạt động join Sys_Object (:30)
}
