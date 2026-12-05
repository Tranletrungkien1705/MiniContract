namespace MiniContract.Models;

// ═══════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 5 (FINAL) — 9 MÀN CHUA_CO:
// 1. Mst_Product/LoadData.cshtml
// 2. Contract_Contract/LoadContract_ContractParty.cshtml
// 3. Contract_Contract/Modal_Mst_Customer.cshtml
// 4. Contract_Contract/Scripts_Pdf_Multi.cshtml
// 5. Contract_Contract/Template.cshtml
// 6. Idealer/IdealerDongAnhSurvey.cshtml
// 7. Idealer/IdealerHaiPhongSurvey.cshtml
// 8. Idealer/IdealerLamKinhSurvey.cshtml
// 9. Idealer/IdealerNinhBinhSurvey.cshtml
// ═══════════════════════════════════════════════════════════════════════

// ── 1. Thông tin mở rộng biến thể BASEPRD / L2PRD (port 1:1 Mst_Product.cs + LoadData.cshtml) ──
public class ProductVariantExtension : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ProductId { get; set; }                           // FK tới Products.Id
    public string ProductCode { get; set; } = "";                // Mã hàng hệ thống (exact)
    public string? OrgID { get; set; }                           // Mã tổ chức nguồn (Mst_Product:13)
    public string? ClientDelType { get; set; } = "RootBasePrd";  // RootBasePrd | BasePrd (LoadData.cshtml:26-30)
    public DateTime? DTimeUsed { get; set; }                     // Thời gian sử dụng gần nhất (:51)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:63)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:64)
}

// ── 2. Hồ sơ mở rộng 100% cột Contract_ContractParty.cs (LoadContract_ContractParty.cshtml) ──
public class ContractPartyExtendedInfo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractPartyId { get; set; }                     // FK tới Parties.Id
    public string ContractCode { get; set; } = "";               // Mã tra cứu hợp đồng (:11)
    public string PartyCode { get; set; } = "";                  // Mã bên tham gia: PARTY_A / PARTY_B (:12)
    public string? OrgID { get; set; }                           // Mã tổ chức nguồn (:15)
    public string? NetworkID { get; set; }                       // Mã mạng (:16)
    public string? NetworkIDParty { get; set; }                  // Network đối tác (:17)
    public string? OrgIDParty { get; set; }                      // OrgID đối tác (:18)
    public string? PartyName { get; set; }                       // Tên đối tác Bên A, Bên B (:19)
    public string? UserCodeSign { get; set; }                    // UserCode người ký cũ (:31)
    public string? UserNameSign { get; set; }                    // UserName người ký cũ (:32)
    public DateTime? SignDateUTC { get; set; }                   // Ngày đối tác ký (:33)
    public string? SignBy { get; set; }                          // Ký bởi ai (:34)
    public string? SignPosition { get; set; }                    // Chức vụ người ký (:35)
    public string? ContractFinishReasonCode { get; set; }        // Mã lý do kết thúc (:40)
    public string? ContractFinishReasonName { get; set; }        // Tên lý do kết thúc (:41)
    public string? ContractFinishReasonFilePath { get; set; }    // Đường dẫn file giải thích kết thúc (:42)
    public string? FinishFileDesc { get; set; }                  // Mô tả file kết thúc (:43)
    public string? FinishDescription { get; set; }               // Mô tả kết thúc (:44)
    public DateTime? FinishedDate { get; set; }                  // Ngày kết thúc (:45)
    public DateTime? FinishedDTimeUTC { get; set; }              // Thời gian kết thúc UTC (:46)
    public string? FinishedBy { get; set; }                      // Kết thúc bởi (:47)
    public DateTime? CancelDTimeUTC { get; set; }                // Thời gian hủy UTC (:48)
    public string? CancelBy { get; set; }                        // Hủy bởi (:49)
    public string? EmailSend { get; set; }                       // Email nhận thông báo (:52)
    public DateTime? SendEmailDTimeUTC { get; set; }             // Thời gian gửi email (:53)
    public string? SendEmailBy { get; set; }                     // Người gửi email (:54)
    public string? ContractType { get; set; }                    // Mã loại hợp đồng (:55)
    public string? ContractTypeName { get; set; }                // Tên loại hợp đồng (:56)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:60)
    public bool FlagCreatePartnerSignFirst { get; set; }         // Cờ bên tạo ký trước (:61)
    public string? ContractFileSpec { get; set; }                // Biên bản chấm dứt HĐ (:65)
    public string? ContractFileName { get; set; }                // Tên file biên bản chấm dứt (:66)
    public string? ContractFinishReasonFilePathVersion { get; set; } // Phiên bản file kết thúc (:67)
    public string? ContractFileRef { get; set; }                 // Tài liệu tham chiếu (:68)
    public string? ContractFileRefName { get; set; }             // Mô tả tài liệu tham chiếu (:69)
    public string? ContractFileVersion { get; set; }             // Phiên bản file (:71)
    public string? CTSPath { get; set; }                         // Đường dẫn chứng thư số (:73)
    public string? InfoToken { get; set; }                       // Thông tin token chữ ký số (:75)
    public bool FlagCheckPageSign { get; set; }                  // 1=trang ký không cần tài khoản, 0=có tài khoản (:76)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:62)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:63)
}

// ── 3. Người ký thuộc bên tham gia (port 1:1 Contract_ContractUser.cs cho Modal_Mst_Customer & Scripts_Pdf_Multi) ──
public class ContractPartyUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";               // Mã hợp đồng (:11)
    public string PartyCode { get; set; } = "";                  // Mã bên tham gia (:12)
    public string UserCodeSysSign { get; set; } = "";            // Mã người ký hệ thống (:13)
    public int Idx { get; set; } = 1;                            // Thứ tự người ký (:14)
    public string? UserCodeSign { get; set; }                    // Mã người ký (:15)
    public string? UserToken { get; set; }                       // Token ký (:16)
    public string UserNameSign { get; set; } = "";               // Tên người ký (:17)
    public string? UserEmail { get; set; }                       // Email người ký (:18)
    public string? UserPhone { get; set; }                       // SĐT người ký (:19)
    public string? UserZalo { get; set; }                        // Zalo người ký (:20)
    public string UserSignSatus { get; set; } = "PENDING";       // Trạng thái ký — giữ chính tả nguồn (:21)
    public DateTime? ConfirmDTimeUTC { get; set; }               // Thời gian ký xác nhận (:22)
    public string? ConfirmBy { get; set; }                       // Người xác nhận (:23)
    public DateTime? SendDateUTC { get; set; }                   // Thời gian gửi ký (:24)
    public string? SignDetailJson { get; set; }                  // JSON chi tiết chữ ký (:25)
    public string? SendBy { get; set; }                          // Người gửi (:26)
    public bool FlagSendUser { get; set; }                       // Cờ đã gửi user (:27)
    public string? AccessKey { get; set; }                       // Mã truy cập (:28)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:29)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:30)
}

// ── 4a. Danh mục tham số ô PDF hợp đồng (port 1:1 Mst_ParamContractElement.cs) ──
public class ParamContractElement : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ParamContractCode { get; set; } = "";          // Mã tham số hệ thống (:11)
    public string ParamContractName { get; set; } = "";          // Tên tham số (ứng với cột hệ thống) (:12)
    public string ParamContractType { get; set; } = "TEXT";      // Loại tham số: TEXT/DATE/NUMBER/CONTRACTNO/CONTRACTDATE (:13)
    public string? ParamContractDes { get; set; }                // Mô tả tham số (:14)
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động (:15)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:16)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:17)
}

// ── 4b. Nội dung thân file PDF hợp đồng (port 1:1 Contract_ContractTBody.cs) ──
public class ContractTBodyRecord : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";               // Mã tra cứu hợp đồng (:11)
    public string? TContractBody { get; set; }                   // Nội dung body hợp đồng (:12)
    public string? ContractFileSpec { get; set; }                // Chuỗi Base64 file (:13)
    public string? ContractFilePath { get; set; }                // Đường dẫn file PDF (:14)
    public string? ContractFileName { get; set; }                // Tên file PDF (:15)
    public bool FlagIsFilePath { get; set; } = true;             // Cờ lưu FilePath (:16)
    public bool FlagContractAvailable { get; set; } = true;      // 0=dùng mẫu, 1=tải file lên (:17)
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC (:18)
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối (:19)
}

// ── 4c. Cấu hình mở rộng ContractElement + dữ liệu lô PDF Multi (Scripts_Pdf_Multi.cshtml) ──
public class ContractElementPdfConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ContractCode { get; set; } = "";               // Mã hợp đồng
    public string ElementID { get; set; } = "";                  // Mã ô ký / tham số (exact)
    public string? PartyCode { get; set; }                       // Mã bên ký
    public string? UserCodeSysSign { get; set; }                 // Mã người ký hệ thống
    public string ElementType { get; set; } = "ELECTRONIC";      // DIGITAL | ELECTRONIC | SHORT | TEXT | CONTRACTDATE
    public string? ParamContractCode { get; set; }               // Nguồn tham số liên kết
    public decimal PageWidth { get; set; } = 794m;               // Độ rộng trang PDF (px)
    public decimal PageHeight { get; set; } = 1123m;             // Chiều cao trang PDF (px)
    public string? ElementImageSpec { get; set; }                // Base64 ảnh ô ký
    public string? ElementImageName { get; set; }                // Tên ảnh ô ký
    public string? ElementJson { get; set; }                     // JSON cấu hình tọa độ ô ký
    public bool FlagIsFilePath { get; set; }                     // Cờ upload ảnh
    public int FontSize1 { get; set; } = 12;                     // Cỡ chữ 1
    public int FontSize2 { get; set; } = 11;                     // Cỡ chữ 2
    public string? ElementOpSys { get; set; }                    // Hệ điều hành khi ký
    public string? ElementBrowser { get; set; }                  // Trình duyệt khi ký
    public string? SignFrom { get; set; } = "WEB";               // Nguồn ký: WEB | MOBILE | TOKEN
    public string? ElementIP { get; set; }                       // IP khi ký
    public string? InfoToken { get; set; }                       // Thông tin token CTS
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── 4d. Dòng dữ liệu lô PDF hàng loạt (Scripts_Pdf_Multi.cshtml) ──────────
public class ContractPdfMultiRow : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string BatchGuid { get; set; } = "";                  // Mã lô tạo nhiều HĐ
    public string ContractCode { get; set; } = "";               // Mã hợp đồng mẫu/lô
    public int RowIdx { get; set; }                              // Thứ tự dòng (currentPdfDataIdx)
    public string CustomerCodeSys { get; set; } = "";            // Mã KH hệ thống
    public string? PartyCode { get; set; } = "PARTY_B";          // Mã bên ký
    public string? UserNameSign { get; set; }                    // Tên người ký dòng này
    public string? UserEmail { get; set; }                       // Email người ký dòng này
    public string ParamsJson { get; set; } = "[]";               // Danh sách [{key,value}] bind vào PDF
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── 5. Mẫu chữ ký cá nhân/tổ chức cho Template.cshtml (#tmpl_signature-item) ──
public class UserSignatureTemplate : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TemplateCode { get; set; } = "";               // Mã mẫu chữ ký (exact)
    public string UserCode { get; set; } = "";                   // Mã người dùng sở hữu
    public string FullName { get; set; } = "";                   // Họ tên hiển thị (.signature-info-fullname)
    public string? Position { get; set; }                        // Chức vụ (.signature-info-position)
    public string? WorkUnit { get; set; }                        // Đơn vị công tác (.signature-info-workunit)
    public string? Email { get; set; }                           // Email (.signature-info-email)
    public string ElementType { get; set; } = "ELECTRONIC";      // ELECTRONIC | DIGITAL | SHORT
    public string? SignatureImageBase64 { get; set; }            // Ảnh chữ ký base64/data URI
    public string? SignByText { get; set; }                      // Văn bản "Ký bởi"
    public string? ElementName { get; set; }                     // Tên trường chữ ký
    public bool FlagDefault { get; set; }                        // Mẫu chữ ký mặc định
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

// ── 6-9. Cấu hình & Nhật ký khảo sát Idealer 4 đại lý (Igoss/Views/Idealer/*.cshtml) ──
public class IdealerSurveyConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                 // DONGANH | HAIPHONG | LAMKINH | NINHBINH
    public string ActionName { get; set; } = "";                 // IdealerDongAnhSurvey | ...
    public string DealerName { get; set; } = "";                 // Tên đại lý Hyundai hiển thị
    public string AppSettingKey { get; set; } = "";              // OS_Idealer_*_Survey_Domain (Web.config)
    public string SurveyDomainUrl { get; set; } = "";            // URL domain khảo sát gốc
    public bool FlagAutoRedirect { get; set; }                   // Cờ tự động chuyển hướng client-side
    public bool FlagActive { get; set; } = true;                 // Cờ hoạt động
    public string? Description { get; set; }                     // Ghi chú cấu hình
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}

public class IdealerSurveyDispatchLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                 // DONGANH | HAIPHONG | LAMKINH | NINHBINH
    public string SurveyId { get; set; } = "";                   // Tham số ID truyền vào khảo sát
    public string? ContractCode { get; set; }                    // Mã hợp đồng liên quan
    public string? CustomerCodeSys { get; set; }                 // Mã KH hệ thống
    public string? CustomerName { get; set; }                    // Tên khách hàng
    public string? PhoneNo { get; set; }                         // Số điện thoại
    public string? Email { get; set; }                           // Email
    public string RedirectUrl { get; set; } = "";                // URL đích sau khi ghép ID an toàn
    public string SurveyStatus { get; set; } = "READY";          // READY | DISPATCHED | OPENED
    public string? Note { get; set; }                            // Ghi chú
    public string? CreateBy { get; set; }                        // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // Thời gian tạo
    public DateTime? LogLUDTimeUTC { get; set; }                 // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                         // Người cập nhật cuối
}
