namespace MiniContract.Models;

// ── Multi-tenant ─────────────────────────────────────────────────────
/// <summary>Tổ chức/khách hàng thuê bao (multi-tenant). Mỗi Org dữ liệu hợp đồng riêng, cô lập.</summary>
public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>Bảng dữ liệu thuộc về 1 Org — bị lọc theo tenant hiện tại + tự đóng dấu OrgId khi tạo.</summary>
public interface IOrgOwned { Guid OrgId { get; set; } }

// ── Enums ────────────────────────────────────────────────────────────
public enum ContractStatus
{
    Draft = 0,           // nháp (nguồn: PENDING)
    Sent = 1,            // đã gửi các bên để ký (nguồn: ONPROCESS)
    PartiallySigned = 2, // một số bên đã ký (nguồn: ONPROCESS)
    Completed = 3,       // đủ chữ ký → hoàn tất (nguồn: CONFIRMED)
    Cancelled = 4        // đã hủy (nguồn: CANCELED)
}

/// <summary>Trạng thái thực hiện hợp đồng (Const.Main.BE.cs:1028-1033).</summary>
public enum EffStatus
{
    Processing = 0, // Đang thực hiện (PROCESSING)
    Finished = 1    // Đã kết thúc (FINISHED)
}

/// <summary>Kênh gửi HĐ/TL và OTP (Const.Main.cs:320-325).</summary>
public enum ChannelKind
{
    Email = 0,
    Sms = 1,
    Zalo = 2
}

public enum PartyRole { PartyA = 0, PartyB = 1, Witness = 2 }   // Bên A / Bên B / Người làm chứng

public enum SignMethod { DigitalCertificate = 0, Otp = 1 }     // Ký số CKS / Ký qua OTP

// ── Danh mục loại hợp đồng ───────────────────────────────────────────
public class ContractType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Name { get; set; } = "";
    public string? Code { get; set; }
    public string? BodyTemplate { get; set; }   // mẫu nội dung mặc định
}

// ── Hợp đồng (port 1:1 Contract_Contract.cs) ─────────────────────────
public class Contract : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";                      // Mã tra cứu HĐ (Contract_Contract.cs:11 ContractCode)
    public string? ContractNo { get; set; }                     // Số hợp đồng (Contract_Contract.cs:15)
    public string? ContractRefNo { get; set; }                  // Số HĐ/TL tham chiếu — bắt buộc khi là phụ lục (:16)
    public string? TContractCode { get; set; }                  // Mã mẫu hợp đồng (:17)
    public string? TContracName { get; set; }                   // Tên mẫu hợp đồng — giữ nguyên chính tả nguồn (:18)
    public string Title { get; set; } = "";                     // Tên hợp đồng (ContractName :19)
    public int? TypeId { get; set; }                            // Loại hợp đồng (ContractType :23)
    public string Body { get; set; } = "";                      // Nội dung hợp đồng
    public decimal Value { get; set; }                          // Giá trị hợp đồng (ValContract)
    public ContractStatus Status { get; set; } = ContractStatus.Draft; // Trạng thái HĐ (ContractStatus :28)
    public EffStatus EffStatus { get; set; } = EffStatus.Processing;   // Trạng thái thực hiện (EffStatus :29)
    public string CreatedBy { get; set; } = "";                 // Người tạo (UserCodeCreate / CreateBy :46,:48)
    public string? Note { get; set; }                           // Ghi chú (Remark :53)

    // ── Ngày tháng & hiệu lực ────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo (CreateDTimeUTC :47)
    public DateTime? ContractDate { get; set; }                 // Ngày hợp đồng (ContractDateUTC :20)
    public DateTime? EffDateStart { get; set; }                 // Ngày hiệu lực (:21)
    public DateTime? EffDateEnd { get; set; }                   // Ngày hết hiệu lực (:22)
    public DateTime? SentAt { get; set; }                       // Thời gian gửi ký
    public DateTime? ApprAt { get; set; }                       // Thời gian duyệt (ApprDTimeUTC :37)
    public string? ApprBy { get; set; }                         // Duyệt bởi (:38)
    public DateTime? CompletedAt { get; set; }                  // Thời gian đủ chữ ký (ConfirmDTimeUTC :49)
    public string? ConfirmBy { get; set; }                      // Xác nhận bởi (:50)
    public DateTime? CancelAt { get; set; }                     // Thời gian hủy (CancelDTimeUTC :51)
    public DateTime? FinishedAt { get; set; }                   // Thời gian kết thúc (FinishedDTimeUTC :45)

    // ── Tiền tệ & giá trị quy đổi / thanh toán ──────────────────────
    public string CurrencyCode { get; set; } = "VND";           // Mã tiền tệ (:24)
    public string? CurrencyName { get; set; } = "Việt Nam Đồng";// Tên loại tiền (:25)
    public decimal CurrencyRate { get; set; } = 1m;             // Tỉ giá (:26)
    public decimal ValExchange { get; set; }                    // Giá trị quy đổi = Value * CurrencyRate (:27)
    public decimal ValPaymented { get; set; }                   // Giá trị đã thanh toán (Contract_ContractParty.cs:37)
    public decimal ValRemain { get; set; }                      // Giá trị còn lại = Value - ValPaymented (:38)

    // ── Hồ sơ & file hợp đồng ────────────────────────────────────────
    public string? ContractFileName { get; set; }               // Tên file HĐ/TL kèm phần mở rộng (:31)
    public string? ContractFilePath { get; set; }               // Đường dẫn file ký (:32)
    public string? ContractFileVersion { get; set; }            // Phiên bản file (:33)
    public string? FilePathActual { get; set; }                 // Đường dẫn file thực tế (:65)

    // ── Cờ nghiệp vụ & kênh gửi ──────────────────────────────────────
    public bool FlagContractAnnex { get; set; }                 // Cờ phụ lục (1=phụ lục, 0=HĐ) (:34)
    public bool FlagOrgCreate { get; set; } = true;             // Cờ Org tạo HĐ (1=đi, 0=đến) (:35)
    public bool FlagCreatePartnerSignFirst { get; set; }        // Cờ bắt buộc bên tạo ký trước (:36)
    public bool FlagCheckOrderSign { get; set; }                // Cờ quy định ký theo thứ tự (:69)
    public bool FlagSysGenAccessKey { get; set; }               // Cờ hệ thống sinh AccessKey khi gửi (:71)
    public bool FlagCheckOTP { get; set; }                      // Cờ xác thực OTP khi ký (:67)
    public bool FlagElement { get; set; }                       // Cờ có ô ký/tham số trên file (:66)
    public bool FlagSendUserAll { get; set; }                   // Cờ đã gửi đến tất cả người ký (:70)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:52)
    public string? ChannelTypeContract { get; set; } = "EMAIL"; // Kênh gửi HĐ/TL: EMAIL,SMS,ZALO (Contract_ContractChannel)
    public string? ChannelTypeOTP { get; set; } = "EMAIL";      // Kênh gửi OTP: EMAIL,SMS,ZALO (:68)

    // ── Lý do & hồ sơ kết thúc hợp đồng ──────────────────────────────
    public string? ContractFinishReasonCode { get; set; }       // Mã lý do kết thúc (:39)
    public string? ContractFinishReasonName { get; set; }       // Tên lý do kết thúc (:40)
    public string? FinishDescription { get; set; }              // Diễn giải kết thúc (:41)
    public string? ContractFinishReasonFilePath { get; set; }   // Đường dẫn file kết thúc (:42)
    public string? ContractFinishReasonFilePathVersion { get; set; } // Phiên bản file kết thúc (:43)
    public string? FinishFileDesc { get; set; }                 // Mô tả file kết thúc (:44)

    // ── Đơn vị & người tạo hợp đồng ──────────────────────────────────
    public string? NNTFullName { get; set; }                    // Tên đơn vị tạo HĐ (:58)
    public string? ContactName { get; set; }                    // Tên liên hệ (:59)
    public string? UserNameCreate { get; set; }                 // Tên người tạo (:60)
    public string? PositionCreate { get; set; }                 // Chức vụ người tạo (:61)
    public string? PhoneNoCreate { get; set; }                  // SĐT người tạo (:62)
    public string? EMailCreate { get; set; }                    // Email người tạo (:63)

    // ── Cấu hình ký số & tạo lô hàng loạt (CreateMulti / SignMulti / InfoSign) ─
    public string? SignType { get; set; } = "USBTOKEN";         // USBTOKEN / SERVER / REMOTE (Const.Main.BE.cs:142)
    public string? SolutionCodeSignature { get; set; }          // Mã giải pháp ký số (Info_Detail:394, Info_Sign:203)
    public string? BatchGuid { get; set; }                      // Mã lô tạo nhiều / ký nhiều (CreateMulti:342, SignMulti:392)
    public string? ContractNoGenMode { get; set; }              // Chế độ sinh số HĐ: SYSGEN / NHAPEXCEL (CreateMulti:556)
    public string? TypefixCode { get; set; }                    // Kiểu tiền/hậu tố: PREFIX / POSTFIX (CreateMulti:565)
    public string? TypefixInput { get; set; }                   // Chuỗi tiền/hậu tố (CreateMulti:572)
    public int? SeqNumberLength { get; set; }                   // Độ dài số tuần tự (CreateMulti:575)

    // ── Navigation ───────────────────────────────────────────────────
    public ContractType? Type { get; set; }
    public List<ContractParty> Parties { get; set; } = [];
    public List<ContractSignature> Signatures { get; set; } = [];
    public List<ContractFile> Files { get; set; } = [];
    public List<ContractElement> Elements { get; set; } = [];

    // ── tính toán ────────────────────────────────────────────────────
    public bool IsOpen => Status is not (ContractStatus.Completed or ContractStatus.Cancelled);
    public int SignedCount => Parties.Count(p => p.HasSigned);
    public string DisplayNo => string.IsNullOrWhiteSpace(ContractNo) ? Code : ContractNo;
}

// ── Các bên tham gia (port 1:1 Contract_ContractParty.cs + Contract_ContractUser.cs) ─
public class ContractParty : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public string Name { get; set; } = "";                      // Tên người ký / đại diện hiển thị (UserNameSign)
    public string? TaxCode { get; set; }                        // Mã số thuế (MST :20)
    public string? Email { get; set; }                          // Email đối tác / người ký (CustomerEmail :23)
    public string? Phone { get; set; }                          // SĐT đối tác / người ký (CustomerPhoneNo :24)
    public PartyRole Role { get; set; } = PartyRole.PartyB;
    public int SignOrder { get; set; } = 1;
    public bool HasSigned { get; set; }
    public DateTime? SignedAt { get; set; }

    // ── Cột mở rộng 1:1 Contract_ContractParty ───────────────────────
    public string? PartyCode { get; set; }                      // Mã bên: PARTY_A / PARTY_B (:12)
    public string? CustomerCodeSys { get; set; }                // Mã đối tác hệ thống (:13)
    public string? CustomerCode { get; set; }                   // Mã đối tác (:14)
    public string? CustomerName { get; set; }                   // Tên đơn vị đối tác (:21)
    public string? CustomerAddress { get; set; }                // Địa chỉ đối tác (:22)
    public string? CustomerWebsite { get; set; }                // Website đối tác (:25)
    public string? CustomerMobilePhone { get; set; }            // Di động đối tác (BindData_Contract_Party_Info)
    public string? ZaloUserID { get; set; }                     // Zalo UserID (:78)
    public string? BankCode { get; set; }                       // Mã ngân hàng (:26)
    public string? BankName { get; set; }                       // Tên ngân hàng (:27)
    public string? BankAccountNo { get; set; }                  // Số tài khoản ngân hàng (:28)
    public string? RepresentName { get; set; }                  // Người đại diện (:29)
    public string? RepresentPosition { get; set; }              // Chức vụ người đại diện (:30)
    public decimal ValContract { get; set; }                    // Giá trị hợp đồng của bên (:36)
    public decimal ValPaymented { get; set; }                   // Đã thanh toán của bên (:37)
    public decimal ValRemain { get; set; }                      // Còn lại của bên (:38)
    public decimal ValExchange { get; set; }                    // Giá trị quy đổi của bên (:39)
    public string? Description { get; set; }                    // Mô tả (:50)
    public string? Remark { get; set; }                         // Ghi chú (:51)
    public bool FlagOrgCreate { get; set; }                     // Cờ đơn vị tạo (:57)
    public string? ContractPartyStatus { get; set; } = "PENDING"; // Trạng thái bên: PENDING/ONPROCESS/APPROVED/CONFIRMED/CANCELED/FINISHED (:58)
    public string? UserToken { get; set; }                      // Token người ký (:59)
    public string? AccessKey { get; set; }                      // Mã truy cập khi FlagSysGenAccessKey (Contract_ContractUser.cs:28)
    public string? UserSignStatus { get; set; } = "PENDING";    // NONE / PENDING / CONFIRMED (Contract_ContractUser.cs:21)

    public Contract Contract { get; set; } = null!;
}

// ── Chữ ký (CKS / OTP — mở rộng 1:1 chứng thư từ Info_Detail & SignMulti) ──
public class ContractSignature : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public int PartyId { get; set; }
    public SignMethod Method { get; set; }
    public string SignerName { get; set; } = "";
    public string? CertSubject { get; set; }                    // Chủ thể chứng thư CN (Info_Detail:1079)
    public string? SignatureValue { get; set; }                 // Giá trị chữ ký base64 / bằng chứng OTP
    public DateTime SignedAt { get; set; } = DateTime.Now;

    // ── Thông tin chứng thư & ngữ cảnh ký 1:1 ────────────────────────
    public string? ElementType { get; set; } = "DIGITAL";       // DIGITAL / ELECTRONIC / SHORT (Contract_ContractElement:15)
    public int PageIdx { get; set; } = 1;                       // Trang đặt chữ ký (Info_Detail:1069)
    public string? SigningReason { get; set; }                  // Lý do ký (Info_Detail:1072)
    public string? SerialNumberCA { get; set; }                 // Số serial chứng thư (Info_Detail:1081, Info_Sign:207)
    public string? CertIssuer { get; set; }                     // Tổ chức cấp chứng thư (Info_Detail:1083)
    public string? CertTaxCode { get; set; }                    // MST trong chứng thư (Info_Detail:1080)
    public DateTime? CertNotBefore { get; set; }                // Chứng thư hiệu lực từ (Info_Detail:1082)
    public DateTime? CertNotAfter { get; set; }                 // Chứng thư hiệu lực đến (Info_Detail:1082)
    public string? SignType { get; set; } = "USBTOKEN";         // USBTOKEN / SERVER / REMOTE (SignMulti:396)
    public string? SignFrom { get; set; } = "WEB";              // WEB / MOBILE / TOKEN (Contract_ContractElement:59)
    public string? BatchGuid { get; set; }                      // Mã lô khi ký nhiều (SignMulti:392)
}

// ── Tài liệu tham chiếu đính kèm (port 1:1 Contract_ContractFiles.cs) ─
public class ContractFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public int Idx { get; set; }                                // Thứ tự tài liệu (:13)
    public string ContractFileName { get; set; } = "";          // Tên file tài liệu (:17)
    public string? ContractFilePath { get; set; }               // Đường dẫn tải file (:16)
    public string? ContractFileDesc { get; set; }               // Mô tả tài liệu (:18)
    public string? RefDocType { get; set; }                     // Loại tài liệu tham chiếu (:19)
    public bool FlagPublic { get; set; } = true;                // true=Công khai (1), false=Nội bộ (0) (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hiệu lực (:21)
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Contract Contract { get; set; } = null!;
}

// ── Ô ký & tham số trên văn bản (port 1:1 Contract_ContractElement.cs) ─
public class ContractElement : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public int? PartyId { get; set; }                           // Bên sở hữu ô ký
    public string ElementId { get; set; } = "";                 // Mã định danh ô ký (ElementID :12)
    public string? PartyCode { get; set; }                      // Mã bên ký (PARTY_A / PARTY_B :13)
    public string ElementType { get; set; } = "DIGITAL";        // DIGITAL / ELECTRONIC / SHORT / TEXT / DATE / NUMBER / CONTRACTNO / CONTRACTDATE (:15)
    public string? ElementCode { get; set; }                    // Mã tham số (:17)
    public string? ElementName { get; set; }                    // Tên hiển thị ô ký/tham số (:38)
    public string? ElementDes { get; set; }                     // Mô tả (:40)
    public int PageIdx { get; set; } = 1;                       // Số trang (:19)
    public decimal ElementX { get; set; }                       // Tọa độ X (:20)
    public decimal ElementY { get; set; }                       // Tọa độ Y (:21)
    public decimal ElementWidth { get; set; } = 180;            // Chiều rộng (:22)
    public decimal ElementHeight { get; set; } = 60;            // Chiều cao (:23)
    public string? ElementTypeValue { get; set; }               // Giá trị điền vào ô (:29)
    public string ElementSignStatus { get; set; } = "Pending";  // Pending / Confirmed (:67)
    public DateTime? TimeOfSigning { get; set; }                // Thời gian ký thực tế (:62)
    public string? ConfirmBy { get; set; }                      // Người ký xác nhận (:70)
    public string? SignTypeCTS { get; set; }                    // Loại chứng thư ký (:64)
    public string? SerialNumberCA { get; set; }                 // Serial chứng thư khi ký
    public string? SigningReason { get; set; }                  // Lý do ký (Info_Detail:1072)

    public Contract Contract { get; set; } = null!;
}
