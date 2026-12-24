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

// ── Danh mục loại hợp đồng (port 1:1 Mst_ContractType + Mst_ContractTypeDtl + Mst_ContractTypeContractNo & LoadMst_ContractType) ─
public class ContractType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? NetworkID { get; set; }                      // NetworkID (Mst_ContractType:11)
    public string Name { get; set; } = "";                      // Tên loại hợp đồng (ContractTypeName :14)
    public string? Code { get; set; }                           // Mã loại hợp đồng (ContractType :12)
    public string? Description { get; set; }                    // Mô tả loại hợp đồng (:15)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:16)
    public string? BodyTemplate { get; set; }                   // Mẫu nội dung mặc định

    // ── Cấu hình sinh số HĐ/TL (Mst_ContractTypeDtl & Mst_ContractTypeContractNo) ─
    public bool FlagGenContractNo { get; set; }                 // true=Hệ thống tự sinh số HĐ/TL, false=Tự nhập (Mst_ContractTypeDtl:12)
    public string? TypefixCode { get; set; }                    // PREFIX / POSTFIX (Mst_ContractTypeContractNo:14)
    public string? TypefixInput { get; set; }                   // Chuỗi tiền/hậu tố (:15)
    public int? SeqNumberLength { get; set; }                   // Độ dài số tuần tự 1..9 (:16)

    // ── Cấu hình kênh gửi HĐ/TL & OTP mặc định (Mst_ContractTypeDtl + Email/SMS/Zalo) ─
    public bool FlagEmailContract { get; set; } = true;         // Gửi ký HĐ qua Email (:13)
    public bool FlagSMSContract { get; set; }                   // Gửi ký HĐ qua SMS (:14)
    public bool FlagZaloContract { get; set; }                  // Gửi ký HĐ qua Zalo (:15)
    public bool FlagEmailOTP { get; set; } = true;              // Gửi OTP qua Email (:16)
    public bool FlagSMSOTP { get; set; }                      // Gửi OTP qua SMS (:17)
    public bool FlagZaloOTP { get; set; }                     // Gửi OTP qua Zalo (:18)
    public string? FormCodeEmailContract { get; set; }          // Mã mẫu nội dung Email gửi ký HĐ
    public string? FormCodeSMSContract { get; set; }            // Mã mẫu nội dung SMS gửi ký HĐ
    public string? FormCodeContractUserID { get; set; }         // Mã mẫu ZaloUserID gửi ký HĐ
    public string? FormCodeContractPhone { get; set; }          // Mã mẫu Zalo SĐT gửi ký HĐ
    public string? FormCodeEmailOTP { get; set; }               // Mã mẫu Email gửi OTP
    public string? FormCodeSMSOTP { get; set; }                 // Mã mẫu SMS gửi OTP
    public string? FormCodeZaloOTP { get; set; }                // Mã mẫu Zalo SĐT gửi OTP
    public string? Remark { get; set; }                         // Ghi chú (Mst_ContractTypeDtl:20)
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? LUBy { get; set; }                           // Người cập nhật cuối (LogLUBy :18)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối (LogLUDTimeUTC :17)
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                          // Mã tổ chức nguồn (Mst_ContractType.OrgID)
    public DateTime? LogLUDTimeUTC { get; set; }                // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                        // Người cập nhật cuối
}

// ── Hợp đồng (port 1:1 Contract_Contract.cs) ─────────────────────────
public class Contract : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";                      // Mã tra cứu HĐ (Contract_Contract.cs:11 ContractCode)
    public string? NetworkID { get; set; }                      // NetworkID (Contract_Contract.cs:13)
    public string? ContractCodeOS { get; set; }                 // Mã HĐ hệ thống ngoài (Contract_Contract.cs:12)
    public bool FlagIsOS { get; set; }                          // Cờ đồng bộ hệ thống ngoài (Contract_Contract.cs:72)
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

    // ── Thông tin token, audit & trạng thái đính kèm (V10 Wave 6) ────
    public string? InfoToken { get; set; }                      // Thông tin chứng thư/token ký (Contract_Contract.cs:64)
    public bool FlagContractAvailable { get; set; } = true;     // Có file HĐ/TL đính kèm (Contract_ContractTBody)
    public string? LUBy { get; set; }                           // Người cập nhật cuối (LogLUBy :57)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối (LogLUDTimeUTC :56)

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

    // ── Enterprise Workflow Pro: Sequential/Parallel, LegalReview, Amend, Terminate ──
    public string WorkflowStage { get; set; } = "Draft";        // Draft | LegalReview | WaitingPartyA | WaitingPartyB | FullyExecuted | Amended | Terminated | Expired
    public string SigningMode { get; set; } = "SEQUENTIAL";     // SEQUENTIAL | PARALLEL
    public string? LegalReviewedBy { get; set; }
    public DateTime? LegalReviewedAt { get; set; }
    public string? LegalReviewNote { get; set; }
    public int? AmendedFromContractId { get; set; }
    public int AmendmentNo { get; set; } = 0;
    public string? TerminationReason { get; set; }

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

    // ── Cột mở rộng 1:1 Contract_ContractUser & Contract_ContractParty ─
    public string? UserCodeSysSign { get; set; }                // Mã đối tượng ký hệ thống (Contract_ContractUser.cs:13)
    public string? UserCodeSign { get; set; }                   // Mã đối tượng ký (Contract_ContractUser.cs:15)
    public string? UserNameSign { get; set; }                   // Tên người ký (Contract_ContractUser.cs:17)
    public string? UserEmail { get; set; }                      // Email người ký (Contract_ContractUser.cs:18)
    public string? UserPhone { get; set; }                      // SĐT người ký (Contract_ContractUser.cs:19)
    public string? UserZalo { get; set; }                       // Zalo người ký (Contract_ContractUser.cs:20)
    public DateTime? SendDateUTC { get; set; }                  // Thời gian gửi người ký (Contract_ContractUser.cs:24)
    public string? SendBy { get; set; }                         // Người gửi (Contract_ContractUser.cs:26)
    public bool FlagSendUser { get; set; }                      // Cờ đã gửi người ký (Contract_ContractUser.cs:27)
    public string? ConfirmBy { get; set; }                      // Người xác nhận ký (Contract_ContractUser.cs:23)
    public string? SignDetailJson { get; set; }                 // JSON chi tiết chữ ký (Contract_ContractUser.cs:25)
    public bool FlagCheckPageSign { get; set; }                 // 1=trang ký không cần TK đăng nhập (Contract_ContractParty.cs:76)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (Contract_ContractParty.cs:60)
    public string? SignPosition { get; set; }                   // Chức vụ người ký (Contract_ContractParty.cs:35)
    public string? EmailSend { get; set; }                      // Email nhận thông báo (:52)
    public DateTime? SendEmailDTimeUTC { get; set; }            // Thời gian gửi email (:53)
    public string? SendEmailBy { get; set; }                    // Người gửi email (:54)
    public string? FinishedBy { get; set; }                     // Người kết thúc hợp đồng (:47)
    public string? CancelBy { get; set; }                       // Người hủy hợp đồng (:49)
    public string? InfoToken { get; set; }                      // Thông tin chứng thư/token của bên (:75)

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
    public string? SupplierCode { get; set; }                   // Mã nhà cung cấp Remote Signing (VNPT-SMARTCA/EFYCA/...)
    public string? RemoteSignAgreementUUID { get; set; }        // Mã thỏa thuận ký số từ xa (AgreementUUID)
    public string? AuthenCode { get; set; }                     // Phương thức xác thực Remote Signing (EXPLICIT/PIN, OTP-SMS)
    public string? SignatureImageBase64 { get; set; }           // DataURL / Base64 PNG ảnh chữ ký tay hoặc chữ ký gõ tên
    public string? SignMode { get; set; }                       // DRAW | TYPE | CKS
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
    public string ElementSignStatus { get; set; } = "PENDING";  // PENDING / CONFIRMED (:67)
    public DateTime? TimeOfSigning { get; set; }                // Thời gian ký thực tế (:62)
    public string? ConfirmBy { get; set; }                      // Người ký xác nhận (:70)
    public string? SignTypeCTS { get; set; }                    // Loại chứng thư ký (:64)
    public string? SerialNumberCA { get; set; }                 // Serial chứng thư khi ký
    public string? SigningReason { get; set; }                  // Lý do ký (Info_Detail:1072)

    // ── Cột mở rộng 1:1 Contract_ContractElement.cs (Scripts_Pdf / ESign) ─
    public string? UserCodeSysSign { get; set; }                // Mã người ký (UserCodeSysSign :14)
    public string? ParamContractCode { get; set; }              // Nguồn dữ liệu tham số (:16)
    public string? DataType { get; set; }                       // Kiểu dữ liệu tham số (Scripts_Pdf_Detail:218)
    public decimal PageWidth { get; set; } = 595;               // Chiều rộng trang PDF (:24)
    public decimal PageHeight { get; set; } = 842;              // Chiều cao trang PDF (:25)
    public string? ElementImageSpec { get; set; }               // Base64 ảnh chữ ký (:34)
    public string? ElementImageName { get; set; }               // Tên file ảnh (:36)
    public string? ElementImageBGSpec { get; set; }             // Base64 ảnh nền khung ký (ESign.cshtml:87)
    public string? FlagIsFilePath { get; set; }                 // Add / Addnull / Update (:50)
    public string? FontSize1 { get; set; }                      // Cỡ chữ hiển thị 1 (:54)
    public string? FontSize2 { get; set; }                      // Cỡ chữ hiển thị 2 (:56)
    public string? ElementOpSys { get; set; }                   // Hệ điều hành lúc ký (:57)
    public string? ElementBrowser { get; set; }                 // Trình duyệt lúc ký (:58)
    public string? SignFrom { get; set; }                       // Nguồn ký web/mobile/token (:59)
    public string? ElementIP { get; set; }                      // Địa chỉ IP lúc ký (:60)
    public string? InfoToken { get; set; }                      // Thông tin token CTS (:66)
    public DateTime? ConfirmDTimeUTC { get; set; }              // Ngày xác nhận ký (:69)
    public string? ElementJson { get; set; }                    // Chuỗi JSON cấu hình ô (:42)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:44)

    public Contract Contract { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════
// WAVE 2 — CỤM MODAL HỢP ĐỒNG (port 1:1 Views/Contract_Contract/Modal.cshtml)
// ═══════════════════════════════════════════════════════════════════════

// ── Danh mục tham số hợp đồng (port 1:1 Mst_Attribute_Contract.cs) ────
public class ContractAttribute : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string AttributeContractCode { get; set; } = "";     // Mã tham số (Modal.cshtml:153)
    public string AttributeName { get; set; } = "";             // Tên tham số (Modal.cshtml:153)
    public string? DefaultValues { get; set; }                  // Dữ liệu mẫu mặc định (Modal.cshtml:153)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động
}

// ── Bước kiểm tra / duyệt ký hợp đồng (port 1:1 Contract_Checker.cs) ──
public class ContractChecker : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = "";              // Mã tra cứu HĐ (Contract_Checker:11)
    public string UserCode { get; set; } = "";                  // Mã đăng nhập người kiểm tra (:12)
    public int Idx { get; set; } = 1;                           // Thứ tự kiểm tra (:13)
    public string UserName { get; set; } = "";                  // Họ tên (:16)
    public string? Email { get; set; }                          // Email hiển thị (Modal.cshtml:216)
    public string? Position { get; set; }                       // Chức vụ (:17)
    public bool FlagChecker { get; set; } = true;               // true=checker (Kiểm tra), false=confirmer (Ký HĐ) (:18)
    public bool FlagCheck { get; set; }                         // Đã kiểm tra (:19)
    public bool FlagSeq { get; set; } = true;                   // Kiểm tra theo thứ tự (:20)
    public string? Remark { get; set; }                         // Ghi chú (:21)
    public string? ACAvatar { get; set; }                       // Ảnh đại diện (:23)
    public DateTime? CheckDTimeUTC { get; set; }                // Thời gian kiểm tra (:24)
    public DateTime? ApprovedDTimeUTC { get; set; }             // Thời gian duyệt (:25)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:26)
}

// ── Phân quyền người dùng trên hợp đồng (port 1:1 Contract_UserInContract.cs) ─
public class ContractUserAccess : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = "";              // Mã tra cứu HĐ (:11)
    public string UserCode { get; set; } = "";                  // Mã người dùng (:12)
    public string UserName { get; set; } = "";                  // Tên người dùng (:13)
    public string? EMail { get; set; }                          // Email (:14)
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian phân quyền
}

// ── Lịch sử gửi / gửi lại HĐ & OTP (port 1:1 Contract_SendHist.cs) ───
public class ContractSendHist : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ContractId { get; set; }
    public string ContractCode { get; set; } = "";              // Mã hợp đồng (:12)
    public string? PartyCode { get; set; }                      // Mã bên đối tác (:13)
    public string? UserToken { get; set; }                      // Token người nhận (:14)
    public string? UserName { get; set; }                       // Họ tên người nhận (:15)
    public DateTime DTimeSend { get; set; } = DateTime.Now;     // Thời gian gửi (:16)
    public string ChannelType { get; set; } = "EMAIL";          // Kênh gửi: EMAIL / SMS / ZALO (:17)
    public string BulletinType { get; set; } = "CONTRACT";      // Loại bản tin: CONTRACT / OTP (:18)
    public string InfoReceive { get; set; } = "";               // Thông tin nhận (email/SĐT/ZaloID) (:19)
    public string? PartyName { get; set; }                      // Tên bên đối tác (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)
    public string? Remark { get; set; }                         // Ghi chú (:22)
    public string? RefCode00 { get; set; }                      // Mã tham chiếu 00 (:25)
    public string? RefCode01 { get; set; }                      // Mã tham chiếu 01 (:26)
    public string? RefCode02 { get; set; }                      // Mã tham chiếu 02 (:27)
    public string? RefCode03 { get; set; }                      // Mã tham chiếu 03 (:28)
    public string? LUBy { get; set; }                           // Người cập nhật cuối (:24)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối (:23)
}

// ── Danh mục tham số chuẩn trên khung PDF (port 1:1 Mst_ParamContractElement.cs) ─
public class ParamContractElement : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ParamContractCode { get; set; } = "";         // Mã tham số hệ thống (:11)
    public string ParamContractName { get; set; } = "";         // Tên tham số hệ thống (:12)
    public string? ParamContractType { get; set; } = "TEXT";    // Loại tham số (:13)
    public string? ParamContractDes { get; set; }               // Mô tả tham số (:14)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:15)
    public string? LUBy { get; set; }                           // Người cập nhật (:17)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật (:16)
    public DateTime? LogLUDTimeUTC { get; set; }                // Thời gian cập nhật cuối UTC (Turbo-B W5 :16)
    public string? LogLUBy { get; set; }                        // Người cập nhật cuối (Turbo-B W5 :17)
}

// ── Danh mục lý do kết thúc hợp đồng (port 1:1 Mst_FinishedContractReason.cs) ─
public class FinishedContractReason : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? NetworkID { get; set; }                        // Mã mạng (:11)
    public string ContractFinishReasonCode { get; set; } = "";  // Mã lý do (VD: F01) (:12)
    public string ContractFinishReasonName { get; set; } = "";  // Tên lý do (:13)
    public string? FinishType { get; set; }                     // Loại kết thúc (:14)
    public string? FinishDescription { get; set; }              // Diễn giải mặc định (:15)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:16)
    public DateTime? LogLUDTimeUTC { get; set; }                // Thời gian cập nhật cuối UTC (:17)
    public string? LogLUBy { get; set; }                        // Người cập nhật cuối (:18)
}

// ═══════════════════════════════════════════════════════════════════════
// WAVE 2 — DANH MỤC HÀNG HÓA (port 1:1 Mst_Product / ProductInformation / Update / BindData)
// ═══════════════════════════════════════════════════════════════════════

// ── Danh mục loại hàng (port 1:1 Mst_ProductType.cs) ─────────────────
public class ProductTypeMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductType { get; set; } = "PRODUCT";        // PRODUCT / SERVICE / COMBO (:11)
    public string ProductTypeName { get; set; } = "";           // Tên loại hàng (:13)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:14)
}

// ── Danh mục nhóm hàng phân cấp (port 1:1 Mst_ProductGroup.cs) ───────
public class ProductGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductGrpCode { get; set; } = "";            // Mã nhóm hàng (:12)
    public string? ProductGrpCodeParent { get; set; }           // Mã nhóm hàng cha (:14)
    public string ProductGrpName { get; set; } = "";            // Tên nhóm hàng (:17)
    public string? ProductGrpDesc { get; set; }                 // Mô tả nhóm hàng (:18)
    public string? BrandCode { get; set; }                      // Mã nhãn hiệu gắn kèm (:19)
    public int ProductGrpLevel { get; set; }                    // Cấp nhóm hàng (0, 1, 2) (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)
}

// ── Danh mục nhãn hiệu (port 1:1 Mst_Brand.cs) ───────────────────────
public class ProductBrand : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string BrandCode { get; set; } = "";                 // Mã nhãn hiệu (:13)
    public string BrandName { get; set; } = "";                 // Tên nhãn hiệu (:17)
    public string? Remark { get; set; }                         // Ghi chú (:21)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:23)
}

// ── Danh mục thuế suất VAT (port 1:1 Mst_VATRate.cs) ─────────────────
public class VatRate : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string VATRateCode { get; set; } = "";               // Mã VAT (0, 5, 8, 10, KCT) (:11)
    public decimal VATRate { get; set; }                        // Thuế suất (%) (:15)
    public string VATDesc { get; set; } = "";                   // Mô tả hiển thị (:17)
    public string? Remark { get; set; }                         // Ghi chú (:19)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)
}

// ── Danh mục thuộc tính hàng hóa (port 1:1 Mst_Attribute.cs) ─────────
public class ProductAttribute : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string AttributeCode { get; set; } = "";             // Mã thuộc tính (:11)
    public string AttributeName { get; set; } = "";             // Tên thuộc tính (:13)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:15)
}

// ── Danh mục trường thông tin động (port 1:1 Prd_DynamicField.cs) ────
public class ProductDynamicField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";                      // Mã trường thông tin (:69)
    public string Title { get; set; } = "";                     // Tên trường hiển thị (:70)
    public int ControlType { get; set; } = 1;                   // 0=Default, 1=TextBox, 3=Select (:50-55)
    public int DataType { get; set; } = 1;                      // 1=String, 2=Int, 3=Double, 4=Bool, 5=DateTime, 6=Date (:57-65)
    public string? DefaultValue { get; set; }                   // Giá trị mặc định (:73)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động
}

// ── Hàng hóa / Dịch vụ / Combo (port 1:1 Mst_Product.cs — đủ 47+ cột) ─
public class Product : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? NetworkID { get; set; }                      // NetworkID (Mst_Product:15)
    public string ProductCode { get; set; } = "";               // Mã hàng hệ thống (:14)
    public string ProductLevelSys { get; set; } = "ROOTPRD";    // ROOTPRD / BASEPRD / L2PRD (:16)
    public string ProductCodeUser { get; set; } = "";           // Mã hàng người dùng (:17)
    public string? BrandCode { get; set; }                      // Mã nhãn hiệu (:18)
    public string? BrandName { get; set; }                      // Tên nhãn hiệu (mb_BrandName :68)
    public string ProductType { get; set; } = "PRODUCT";        // PRODUCT / SERVICE / COMBO (:19)
    public string? ProductTypeName { get; set; }                // Tên loại hàng (mpt_ProductTypeName :72)
    public string ProductGrpCode { get; set; } = "";            // Mã nhóm hàng (:20)
    public string? ProductGrpName { get; set; }                 // Tên nhóm hàng (mpg_ProductGrpName :69)
    public string ProductName { get; set; } = "";               // Tên hàng (:21)
    public string? ProductNameEN { get; set; }                  // Tên tiếng Anh (:22)
    public string? ProductBarCode { get; set; }                 // Mã vạch (:23)
    public string? ProductCodeNetwork { get; set; }             // Mã hàng mạng lưới (:24)
    public string? ProductCodeBase { get; set; }                // Mã hàng cơ bản (:25)
    public string? ProductCodeRoot { get; set; }                // Mã hàng gốc (:26)
    public string? ProductDelType { get; set; } = "ROOTPRD";    // Cấp xóa (BindDataMst_Product:146)
    public bool FlagSerial { get; set; }                        // Quản lý Serial (:29)
    public bool FlagLot { get; set; }                           // Quản lý Lô (:30)
    public bool FlagFG { get; set; }                            // Thành phẩm (:50)
    public decimal ValConvert { get; set; } = 1m;               // SL quy đổi (:31)
    public string? VATRateCode { get; set; } = "10";            // Mã VAT (:32)
    public decimal VATRate { get; set; } = 10m;                 // Thuế suất VAT (mvat_VATRate :74)
    public string? UnitCode { get; set; }                       // Đơn vị tính (:33)
    public bool FlagSell { get; set; } = true;                  // Được bán (:34)
    public bool FlagBuy { get; set; } = true;                   // Được mua (:35)
    public decimal UPBuy { get; set; }                          // Giá mua (:36)
    public decimal UPSell { get; set; }                         // Giá bán (:37)
    public decimal QtyMaxSt { get; set; }                       // Tồn lớn nhất (:38)
    public decimal QtyMinSt { get; set; }                       // Tồn nhỏ nhất (:39)
    public decimal QtyEffSt { get; set; }                       // Tồn tối ưu (:40)
    public string? ListOfPrdDynamicFieldValue { get; set; }     // JSON trường thông tin bổ sung (:41)
    public string? ProductStd { get; set; }                     // Tiêu chuẩn (:42)
    public string? ProductExpiry { get; set; }                  // Hạn sử dụng (:43)
    public string? ProductQuyCach { get; set; }                 // Quy cách (:44)
    public string? ProductMnfUrl { get; set; }                  // URL nhà sản xuất (:45)
    public string? ProductIntro { get; set; }                   // Giới thiệu (:46)
    public string? ProductUserGuide { get; set; }               // Hướng dẫn sử dụng (:47)
    public string? ProductDrawing { get; set; }                 // Bản vẽ kỹ thuật (:48)
    public string? ProductOrigin { get; set; }                  // Xuất xứ (:49)
    public string? CustomField1 { get; set; }                   // Trường tùy biến 1 (:52)
    public string? CustomField2 { get; set; }                   // Trường tùy biến 2 (:53)
    public string? CustomField3 { get; set; }                   // Trường tùy biến 3 (:54)
    public string? CustomField4 { get; set; }                   // Trường tùy biến 4 (:55)
    public string? CustomField5 { get; set; }                   // Trường tùy biến 5 (:56)
    public string? Remark { get; set; }                         // Ghi chú (:62)
    public bool FlagActive { get; set; } = true;                // Trạng thái hoạt động (1=Đang KD, 0=Ngừng KD) (:61)
    public string? SolutionCode { get; set; }                   // Mã giải pháp (:75)
    public string? CodeGuid { get; set; }                       // CodeGuid (:79)
    public string? CreateBy { get; set; }                       // Người tạo (:58)
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo (:57)
    public string? LUBy { get; set; }                           // Người cập nhật cuối (:60)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối (:59)

    // ── Navigation ───────────────────────────────────────────────────
    public List<ProductImage> Images { get; set; } = [];
    public List<ProductFile> Files { get; set; } = [];
    public List<ProductAttributeValue> Attributes { get; set; } = [];
}

// ── Ảnh hàng hóa (port 1:1 Mst_ProductImages.cs) ─────────────────────
public class ProductImage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ProductId { get; set; }
    public int Idx { get; set; }                                // Thứ tự ảnh (0..4) (:12)
    public string ProductCode { get; set; } = "";               // Mã hàng hệ thống (:14)
    public string ProductImagePath { get; set; } = "";          // Đường dẫn hoặc base64 (:16)
    public string? ProductImageSpec { get; set; }               // Thông số ảnh (:17)
    public bool FlagIsImagePath { get; set; } = true;           // true=URL/path, false=upload base64 (:18)
    public string? ProductImageName { get; set; }               // Tên file ảnh (:19)
    public string? ProductImageDesc { get; set; }               // Mô tả ảnh (:20)
    public bool FlagPrimaryImage { get; set; }                  // Ảnh chính (:21)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:22)

    public Product Product { get; set; } = null!;
}

// ── File đính kèm hàng hóa (port 1:1 Mst_ProductFiles.cs) ────────────
public class ProductFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ProductId { get; set; }
    public int Idx { get; set; }                                // Thứ tự file (:12)
    public string ProductCode { get; set; } = "";               // Mã hàng hệ thống (:14)
    public string? ProductFileSpec { get; set; }                // Loại MIME / định dạng (:16)
    public string ProductFilePath { get; set; } = "";           // Đường dẫn tải hoặc data URL (:17)
    public bool FlagIsFilePath { get; set; } = true;            // true=đã lưu path, false=upload mới (:18)
    public string ProductFileName { get; set; } = "";           // Tên file (:19)
    public string? ProductFileDesc { get; set; }                // Mô tả file (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)

    public Product Product { get; set; } = null!;
}

// ── Giá trị thuộc tính gắn hàng hóa (port 1:1 Prd_Attribute.cs) ──────
public class ProductAttributeValue : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = "";               // Mã hàng hệ thống (:12)
    public string AttributeCode { get; set; } = "";             // Mã thuộc tính (:13)
    public string? AttributeName { get; set; }                  // Tên thuộc tính hiển thị
    public string AttributeValue { get; set; } = "";            // Giá trị thuộc tính (:15)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:16)

    public Product Product { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════
// WAVE 3 — CHI NHÁNH/ĐƠN VỊ (Mst_NNT + Mst_OrgSignConfig), KHÁCH HÀNG (Mst_Customer), NGƯỜI DÙNG (Sys_User)
// ═══════════════════════════════════════════════════════════════════════

// ── Chi nhánh / Đơn vị nộp thuế (port 1:1 Mst_NNT.cs) ────────────────
public class OrgBranch : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrgCode { get; set; } = "";                   // Mã chi nhánh (Mst_NNT.OrgID)
    public string? NetworkID { get; set; }                      // NetworkID
    public string MST { get; set; } = "";                       // Mã số thuế (bắt buộc)
    public string? MSTParent { get; set; }                      // Đơn vị trực thuộc cấp trên
    public string NNTFullName { get; set; } = "";               // Tên đơn vị / Chi nhánh
    public string? NNTShortName { get; set; }                   // Tên viết tắt
    public string NNTAddress { get; set; } = "";                // Địa chỉ
    public string? NNTPhone { get; set; }                       // ĐT cố định
    public string? NNTMobile { get; set; }                      // ĐT di động
    public string? NNTFax { get; set; }                         // Fax
    public string? ProvinceCode { get; set; }                   // Mã tỉnh/thành
    public string? ProvinceName { get; set; }                   // Tên tỉnh/thành
    public string? DistrictCode { get; set; }                   // Mã quận/huyện
    public string? DistrictName { get; set; }                   // Tên quận/huyện
    public string? AreaCode { get; set; }                       // Mã vùng thị trường
    public string? AreaName { get; set; }                       // Tên vùng thị trường
    public string? DLCode { get; set; }                         // Đại lý giới thiệu
    public string? BizType { get; set; }                        // Loại hình tổ chức
    public string? BizFieldCode { get; set; }                   // Lĩnh vực hoạt động
    public string? BizSizeCode { get; set; }                    // Quy mô tổ chức
    public string PresentBy { get; set; } = "";                 // Người đại diện
    public string? NNTPosition { get; set; }                    // Chức vụ người đại diện
    public string? PresentIDNo { get; set; }                    // Số giấy tờ tùy thân
    public string? PresentIDType { get; set; }                  // Loại giấy tờ (CCCD/CMND/HC)
    public string? GovTaxID { get; set; }                       // CQT quản lý
    public string ContactName { get; set; } = "";               // Người liên hệ
    public string? ContactPhone { get; set; }                   // ĐT liên hệ
    public string ContactEmail { get; set; } = "";              // Email liên hệ
    public string? Website { get; set; }                        // Website
    public string? AccNo { get; set; }                          // Số tài khoản ngân hàng
    public string? AccHolder { get; set; }                      // Chủ tài khoản
    public string? BankName { get; set; }                       // Ngân hàng
    public string? SignType { get; set; } = "USBTOKEN";         // Loại ký mặc định: USBTOKEN / SERVER / REMOTE
    public string? CANumber { get; set; }                       // Số seri chứng thư số chính
    public string? CAOrg { get; set; }                          // Tổ chức cấp CTS
    public DateTime? CAEffDTimeUTCStart { get; set; }           // Hiệu lực CTS từ
    public DateTime? CAEffDTimeUTCEnd { get; set; }             // Hiệu lực CTS đến
    public bool FlagActive { get; set; } = true;                // Trạng thái hoạt động
    public string? Remark { get; set; }                         // Ghi chú
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? LUBy { get; set; }                           // Người cập nhật cuối
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối

    public List<OrgSignConfig> SignConfigs { get; set; } = [];
}

// ── Cấu hình chữ ký số của chi nhánh (port 1:1 Mst_OrgSignConfig.cs) ─
public class OrgSignConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int OrgBranchId { get; set; }                        // FK tới OrgBranch
    public string OrgCode { get; set; } = "";                   // Mã chi nhánh (OrgID)
    public string? NetworkID { get; set; }                      // NetworkID
    public string SignType { get; set; } = "USBTOKEN";          // USBTOKEN / SERVER / REMOTE
    public string? CANumber { get; set; }                       // Số seri chứng thư số
    public string? CAOrg { get; set; }                          // Tổ chức cấp CTS
    public DateTime? CAEffDTimeUTCStart { get; set; }           // Thời gian bắt đầu hiệu lực
    public DateTime? CAEffDTimeUTCEnd { get; set; }             // Thời gian hết hiệu lực
    public string? CTSPath { get; set; }                        // Đường dẫn CTS (nếu có)
    public string? CTSPwd { get; set; }                         // Mật khẩu CTS
    public string? ServerSignFilePath { get; set; }             // Đường dẫn file ký server (.pfx/.p12)
    public string? ServerSignPassword { get; set; }             // Mật khẩu file ký server
    public string? SupplierCode { get; set; }                   // Nhà cung cấp Remote Signing
    public string? RemoteSignAgreementUUID { get; set; }        // AgreementUUID ký từ xa
    public string? RemoteSignPassCode { get; set; }             // PassCode ký từ xa
    public string? AuthenCode { get; set; }                     // Hình thức xác thực (EXPLICIT/PIN, OTP-SMS...)
    public bool FlagActive { get; set; } = true;                // Trạng thái hoạt động
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? UpdateBy { get; set; }                       // Người cập nhật
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật

    public OrgBranch OrgBranch { get; set; } = null!;
}

// ── Danh mục nhóm khách hàng (port 1:1 Mst_CustomerGroup.cs — đủ 13 cột nguồn) ─────────
public class CustomerGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CustomerGrpCode { get; set; } = "";           // Mã nhóm khách hàng
    public string CustomerGrpName { get; set; } = "";           // Tên nhóm khách hàng
    public string? CustomerGrpDesc { get; set; }                // Mô tả
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                          // Mã tổ chức nguồn
    public string? NetworkID { get; set; }                      // Mã mạng
    public string? CustomerGrpCodeParent { get; set; }          // Mã nhóm khách hàng cha
    public string? CustomerGrpBUCode { get; set; }              // Mã phân cấp BU
    public string? CustomerGrpBUPattern { get; set; }           // Chuỗi đường dẫn phân cấp BU
    public int CustomerGrpLevel { get; set; }                   // Cấp phân cấp (0 = gốc)
    public string? CodeGuid { get; set; }                       // Mã định danh GUID nguồn
    public DateTime? LogLUDTimeUTC { get; set; }                // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                        // Người cập nhật cuối
}

// ── Danh mục loại khách hàng (port 1:1 Mst_CustomerType.cs) ──────────
public class CustomerTypeMaster : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CustomerType { get; set; } = "";              // Mã loại khách hàng (DN, CN, DL)
    public string CustomerTypeName { get; set; } = "";          // Tên loại khách hàng
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động
}

// ── Danh mục nguồn khách hàng (port 1:1 Mst_CustomerSource.cs — đủ 12 cột nguồn) ───────
public class CustomerSource : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string CustomerSourceCode { get; set; } = "";        // Mã nguồn khách
    public string CustomerSourceName { get; set; } = "";        // Tên nguồn khách
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động
    [System.Text.Json.Serialization.JsonPropertyName("sourceOrgId")] public string? OrgID { get; set; }                          // Mã tổ chức nguồn
    public string? NetworkID { get; set; }                      // Mã mạng
    public string? CustomerSourceCodeParent { get; set; }       // Mã nguồn khách hàng cha
    public string? CustomerSourceBUCode { get; set; }           // Mã phân cấp BU
    public string? CustomerSourceBUPattern { get; set; }        // Chuỗi đường dẫn phân cấp BU
    public int CustomerSourceLevel { get; set; }                // Cấp phân cấp (0 = gốc)
    public string? CustomerSourceDesc { get; set; }             // Mô tả nguồn khách hàng
    public DateTime? LogLUDTimeUTC { get; set; }                // Thời gian cập nhật cuối UTC
    public string? LogLUBy { get; set; }                        // Người cập nhật cuối
}

// ── Khách hàng / Đối tác (port 1:1 Mst_Customer.cs) ──────────────────
public class Customer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? NetworkID { get; set; }                      // NetworkID
    public string CustomerCodeSys { get; set; } = "";           // Mã KH hệ thống
    public string CustomerCode { get; set; } = "";              // Mã khách hàng
    public string? CustomerType { get; set; }                   // Mã loại khách hàng
    public string? CustomerTypeName { get; set; }               // Tên loại khách hàng (mct_CustomerTypeName)
    public string? CustomerGrpCode { get; set; }                // Mã nhóm khách hàng
    public string? CustomerGrpName { get; set; }                // Tên nhóm khách hàng (mcg_CustomerGrpName)
    public string? CustomerSourceCode { get; set; }             // Mã nguồn khách
    public string? CustomerSourceName { get; set; }             // Tên nguồn khách (mcs_CustomerSourceName)
    public string? CustomerSourceNameActual { get; set; }       // Nguồn khách thực tế (Mst_Customer.cs:20)
    public string CustomerName { get; set; } = "";              // Tên khách hàng
    public string? CustomerNameEN { get; set; }                 // Tên tiếng Anh
    public string? CustomerGender { get; set; }                 // Giới tính
    public string? CustomerPhoneNo { get; set; }                // ĐT cố định
    public string? CustomerMobilePhone { get; set; }            // ĐT di động
    public string? CustomerAddress { get; set; }                // Địa chỉ
    public string? CustomerEmail { get; set; }                  // Email
    public DateTime? CustomerDateOfBirth { get; set; }          // Ngày sinh / Ngày thành lập
    public string? CustomerAvatarName { get; set; }             // Tên file ảnh đại diện (Mst_Customer.cs:30)
    public string? CustomerAvatarPath { get; set; }             // Đường dẫn/URL ảnh đại diện (:33)
    public string? ProvinceCode { get; set; }                   // Mã tỉnh/thành
    public string? ProvinceName { get; set; }                   // Tên tỉnh/thành
    public string? DistrictCode { get; set; }                   // Mã quận/huyện
    public string? DistrictName { get; set; }                   // Tên quận/huyện
    public string? WardCode { get; set; }                       // Mã phường/xã
    public string? WardName { get; set; }                       // Tên phường/xã
    public string? AreaCode { get; set; }                       // Mã khu vực
    public string? AreaName { get; set; }                       // Tên khu vực
    public string? GovIDType { get; set; }                      // Loại giấy tờ
    public string? GovIDCardNo { get; set; }                    // Số CCCD/CMND
    public DateTime? GovIDCardDate { get; set; }                // Ngày cấp giấy tờ (Mst_Customer.cs:39)
    public string? GovIDCardPlace { get; set; }                 // Nơi cấp giấy tờ (Mst_Customer.cs:40)
    public string? ListOfCustDynamicFieldValue { get; set; }    // JSON thông tin bổ sung động (Mst_Customer.cs:58)
    public string? GLN { get; set; }                            // Mã GLN (Mst_Customer.cs:71)
    public string? TaxCode { get; set; }                        // Mã số thuế (TaxCode)
    public string? MST { get; set; }                            // Mã số thuế xuất HĐ/ký kết
    public string? BankCode { get; set; }                       // Mã ngân hàng
    public string? BankName { get; set; }                       // Tên ngân hàng
    public string? BankAccountNo { get; set; }                  // Số tài khoản
    public string? RepresentName { get; set; }                  // Người đại diện
    public string? RepresentPosition { get; set; }              // Chức vụ người đại diện
    public string? UserCodeOwner { get; set; }                  // Người phụ trách (Sở hữu)
    public string? ContactName { get; set; }                    // Người liên hệ
    public string? ContactPhone { get; set; }                   // ĐT liên hệ
    public string? ContactEmail { get; set; }                   // Email liên hệ
    public string? Fax { get; set; }                            // Fax
    public string? Facebook { get; set; }                       // Facebook
    public string? ZaloUserID { get; set; }                     // ZaloUserID liên kết (BindDataZaloCustomerInfo)
    public string? InvoiceCustomerName { get; set; }            // Người mua hàng
    public string? InvoiceCustomerAddress { get; set; }         // Địa chỉ nhận HĐ
    public string? InvoiceOrgName { get; set; }                 // Tên tổ chức nhận HĐ
    public string? InvoiceEmailSend { get; set; }               // Email nhận HĐ
    public bool FlagDealer { get; set; }                        // Là đại lý
    public bool FlagSupplier { get; set; }                      // Là nhà cung cấp
    public bool FlagEndUser { get; set; }                       // Là khách hàng cuối
    public bool FlagShipper { get; set; }                       // Là đơn vị giao hàng
    public bool FlagBank { get; set; }                          // Là ngân hàng
    public bool FlagInsurrance { get; set; }                    // Là bảo hiểm
    public bool FlagActive { get; set; } = true;                // Trạng thái hoạt động
    public string? Remark { get; set; }                         // Ghi chú
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? LUBy { get; set; }                           // Người cập nhật cuối
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối
}

// ── Người dùng hệ thống (port 1:1 Sys_User.cs) ────────────────────────
public class SysUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string? NetworkID { get; set; }                      // NetworkID
    public string UserCode { get; set; } = "";                  // Mã người dùng / Tên đăng nhập
    public string UserName { get; set; } = "";                  // Họ tên đầy đủ
    public string UserPasswordHash { get; set; } = "";          // Mật khẩu đã băm (không trả qua API)
    public string? PhoneNo { get; set; }                        // Số điện thoại
    public string? EMail { get; set; }                          // Email
    public string? MST { get; set; }                            // MST chi nhánh trực thuộc
    public string? OrganCode { get; set; }                      // Mã cơ quan/đơn vị
    public string? DepartmentCode { get; set; }                 // Mã phòng ban
    public string? DepartmentName { get; set; }                 // Tên phòng ban
    public string? Position { get; set; }                       // Chức vụ
    public string UserType { get; set; } = "User";              // Loại người dùng: Admin / Manager / User
    public string? Avatar { get; set; }                         // Ảnh đại diện
    public string? UUID { get; set; }                           // UUID
    public bool FlagDLAdmin { get; set; }                       // Quản trị đại lý
    public bool FlagSysAdmin { get; set; }                      // Quản trị hệ thống
    public bool FlagNNTAdmin { get; set; }                      // Quản trị đơn vị
    public bool FlagViewOrgCreate { get; set; } = true;         // Quyền xem/QL HĐ đi
    public bool FlagViewOtherOrgCreate { get; set; } = true;    // Quyền xem/QL HĐ đến
    public bool FlagActive { get; set; } = true;                // Trạng thái hoạt động
    public string? ACId { get; set; }                           // Account ID (SSO)
    public string? ACLanguage { get; set; } = "vi";             // Ngôn ngữ
    public string? ACTimeZone { get; set; } = "7";              // Múi giờ
    public string? Remark { get; set; }                         // Ghi chú
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? LUBy { get; set; }                           // Người cập nhật cuối
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối
}

// ═══════════════════════════════════════════════════════════════════════
// WAVE 5 — MẪU HỢP ĐỒNG (Contract_TempContract) & THÀNH PHẦN HÀNG HÓA (Prd_BOM)
// ═══════════════════════════════════════════════════════════════════════

// ── Mẫu hợp đồng (port 1:1 Contract_TempContract.cs) ──────────────────
public class TempContract : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TContractCode { get; set; } = "";             // Mã mẫu hợp đồng (TContractCode :11)
    public string? NetworkID { get; set; }                      // NetworkID (:12)
    public string? OrgCode { get; set; }                        // Mã chi nhánh (OrgID :13)
    public string? ContractType { get; set; }                   // Mã loại hợp đồng (:14)
    public int? TypeId { get; set; }                            // FK logic tới ContractType
    public string TContracName { get; set; } = "";              // Tên mẫu hợp đồng — giữ chính tả nguồn (:15)
    public string? ContractName { get; set; }                   // Tên hợp đồng mặc định (:17)
    public string? TContractBody { get; set; }                  // Nội dung mẫu hợp đồng (:16)
    public string? TContractFileName { get; set; }              // Tên file mẫu (:19)
    public string? TContractFilePath { get; set; }              // Đường dẫn file mẫu (:20)
    public string? TContractFileVersion { get; set; }           // Phiên bản file mẫu (:21)
    public bool FlagIsFilePath { get; set; } = true;            // Cờ file path hay upload mới (:29)
    public bool FlagCreatePartnerSignFirst { get; set; }        // Cờ bên tạo ký trước (:22)
    public bool FlagCheckOrderSign { get; set; }                // Cờ ký theo thứ tự (:30)
    public bool FlagSysGenAccessKey { get; set; }               // Cờ hệ thống sinh AccessKey (:31)
    public string? Remark { get; set; }                         // Ghi chú (:23)
    public bool FlagActive { get; set; } = true;                // Trạng thái: true=Sử dụng, false=Đã dừng (:24)
    public string? CreateBy { get; set; }                       // Người tạo (:26)
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo (:25)
    public string? LUBy { get; set; }                           // Người cập nhật cuối (:28)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật cuối (:27)

    public List<TempContractParty> Parties { get; set; } = [];
    public List<TempContractUser> Users { get; set; } = [];
    public List<TempContractElement> Elements { get; set; } = [];
    public List<TempContractFile> Files { get; set; } = [];
}

// ── Các bên trong mẫu hợp đồng (port 1:1 Contract_TempContractParty.cs) ─
public class TempContractParty : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int TempContractId { get; set; }                     // FK tới TempContract
    public string TContractCode { get; set; } = "";             // Mã mẫu hợp đồng (:11)
    public string PartyCode { get; set; } = "PARTY_A";          // Mã bên: PARTY_A / PARTY_B (:12)
    public string? CustomerCodeSys { get; set; }                // Mã KH hệ thống (:13)
    public string? CustomerCode { get; set; }                   // Mã khách hàng (:15)
    public string? CustomerName { get; set; }                   // Tên đối tác (:19)
    public string? MST { get; set; }                            // Mã số thuế (:17)
    public string? CustomerAddress { get; set; }                // Địa chỉ (:20)
    public string? CustomerEmail { get; set; }                  // Email (:21)
    public string? CustomerPhoneNo { get; set; }                // Điện thoại (:22)
    public string? CustomerWebsite { get; set; }                // Website (:23)
    public string? BankAccountNo { get; set; }                  // Số tài khoản (:16)
    public string? BankCode { get; set; }                       // Mã ngân hàng (:24)
    public string? BankName { get; set; }                       // Tên ngân hàng (:25)
    public string? RepresentName { get; set; }                  // Người đại diện (:26)
    public string? RepresentPosition { get; set; }              // Chức vụ người đại diện (:27)
    public string? Description { get; set; }                    // Mô tả (:28)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:29)

    public TempContract TempContract { get; set; } = null!;
}

// ── Người ký trong mẫu hợp đồng (port 1:1 Contract_TempContractUser.cs) ─
public class TempContractUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int TempContractId { get; set; }                     // FK tới TempContract
    public string TContractCode { get; set; } = "";             // Mã mẫu hợp đồng (:11)
    public string PartyCode { get; set; } = "PARTY_A";          // Mã bên (:12)
    public int Idx { get; set; } = 1;                           // Thứ tự ký (:14)
    public string? UserCodeSysSign { get; set; }                // Mã đối tượng ký hệ thống (:13)
    public string? UserCodeSign { get; set; }                   // Mã đối tượng ký (:15)
    public string UserNameSign { get; set; } = "";              // Tên người ký (:16)
    public string? UserEmail { get; set; }                      // Email người ký (:17)
    public string? UserPhone { get; set; }                      // SĐT người ký (:18)
    public string? UserZalo { get; set; }                       // Zalo người ký (:19)
    public string? AccessKey { get; set; }                      // Mã xác thực truy cập (:22)
    public string? SignDetailJson { get; set; }                 // Cấu hình chi tiết ký JSON (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)

    public TempContract TempContract { get; set; } = null!;
}

// ── Ô ký & tham số trên mẫu hợp đồng (port 1:1 Contract_TempElement.cs) ─
public class TempContractElement : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int TempContractId { get; set; }                     // FK tới TempContract
    public string TContractCode { get; set; } = "";             // Mã mẫu hợp đồng (:11)
    public string ElementId { get; set; } = "";                 // Mã ô ký (:12)
    public string? SignByCode { get; set; }                     // Mã bên ký (:13)
    public string? DataType { get; set; }                       // Kiểu dữ liệu (:14)
    public string ElementType { get; set; } = "DIGITAL";        // Loại ô ký: DIGITAL/ELECTRONIC/SHORT/CONTRACTNO/CONTRACTDATE/TEXT/DATE/NUMBER (:15)
    public string? ParamContractCode { get; set; }              // Nguồn dữ liệu tham số (:16)
    public string? ElementCode { get; set; }                    // Mã tham số (:17)
    public string? ElementName { get; set; }                    // Tên trường (:39)
    public string? ElementDes { get; set; }                     // Mô tả (:41)
    public string? ElementTypeValue { get; set; }               // Giá trị mặc định (:30)
    public int PageIdx { get; set; } = 1;                       // Số trang (:20)
    public decimal ElementX { get; set; }                       // Tọa độ X (:21)
    public decimal ElementY { get; set; }                       // Tọa độ Y (:22)
    public decimal ElementWidth { get; set; } = 180;            // Chiều rộng (:23)
    public decimal ElementHeight { get; set; } = 60;            // Chiều cao (:24)
    public decimal PageWidth { get; set; } = 595;               // Chiều rộng trang (:25)
    public decimal PageHeight { get; set; } = 842;              // Chiều cao trang (:26)
    public string? ElementImageName { get; set; }               // Tên ảnh (:37)
    public string? FlagIsFilePath { get; set; }                 // Cờ upload ảnh (:49)
    public string? SignTypeCTS { get; set; }                    // Loại chứng thư ký (:53)
    public string? ElementJson { get; set; }                    // Chuỗi JSON mô tả ô (:19)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:43)

    public TempContract TempContract { get; set; } = null!;
}

// ── Tài liệu đính kèm mẫu hợp đồng (port 1:1 Contract_TempContractFiles.cs) ─
public class TempContractFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int TempContractId { get; set; }                     // FK tới TempContract
    public string TContractCode { get; set; } = "";             // Mã mẫu hợp đồng (:12)
    public int Idx { get; set; }                                // Thứ tự tài liệu (:13)
    public string ContractFileName { get; set; } = "";          // Tên file (:17)
    public string? ContractFilePath { get; set; }               // Đường dẫn file (:16)
    public string? ContractFileDesc { get; set; }               // Mô tả file (:18)
    public string? RefDocType { get; set; }                     // Loại tài liệu tham chiếu (:19)
    public bool FlagPublic { get; set; } = true;                // 1=Công khai, 0=Nội bộ (:20)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:21)

    public TempContract TempContract { get; set; } = null!;
}

// ── Thành phần / nguyên liệu hàng hóa (port 1:1 Prd_BOM.cs) ──────────
public class ProductBom : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ParentProductId { get; set; }                    // FK tới Product cha
    public string ProductCodeParent { get; set; } = "";         // Mã hàng cha hệ thống (ProductCodeParent :15)
    public int ComponentProductId { get; set; }                 // ID hàng hóa thành phần
    public string ProductCode { get; set; } = "";               // Mã hàng thành phần hệ thống (:12)
    public string? ProductCodeUser { get; set; }                // Mã hàng người dùng thành phần (mp_ProductCodeUser :28)
    public string? ProductName { get; set; }                    // Tên hàng thành phần (mp_ProductName :23)
    public string? UnitCode { get; set; }                       // Đơn vị tính
    public decimal Qty { get; set; } = 1m;                      // Số lượng cấu thành (:16)
    public decimal UPBuy { get; set; }                          // Giá mua thành phần (mp_UPBuy :25)
    public decimal UPSell { get; set; }                         // Giá bán thành phần (mp_UPSell :27)
    public bool FlagActive { get; set; } = true;                // Cờ hoạt động (:17)
    public string? CreateBy { get; set; }                       // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian tạo
    public string? LUBy { get; set; }                           // Người cập nhật (:19)
    public DateTime? UpdatedAt { get; set; }                    // Thời gian cập nhật (:18)

    public Product ParentProduct { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════
// WAVE 7 — KẾT QUẢ XỬ LÝ LÔ HỢP ĐỒNG (port 1:1 Contract_Result)
// ═══════════════════════════════════════════════════════════════════════
/// <summary>Kết quả kiểm tra, lưu nháp hoặc ký &amp; gửi lô hợp đồng (port 1:1 Contract_Result trong Contract_ContractPartyUI.cs:65-92).</summary>
public class ContractBatchResult : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string BatchGuid { get; set; } = "";                 // Mã định danh lô xử lý
    public string ActionType { get; set; } = "SAVEDRAFT";       // SAVEDRAFT | SAVEANDSEND | SIGNMULTIANDSENDMESSAGE | SENDMULTI
    public int? ContractId { get; set; }                        // ID hợp đồng nội bộ (nếu đã tạo/tồn tại)
    public string? ContractCode { get; set; }                   // Mã tra cứu hợp đồng (ContractCode)
    public string? ContractNo { get; set; }                     // Số hợp đồng (ContractNo)
    public DateTime? ApprDTimeUTC { get; set; }                 // Thời gian duyệt/ký
    public string? CustomerCode { get; set; }                   // Mã khách hàng
    public string? CustomerMST { get; set; }                    // MST đối tác
    public string? CustomerName { get; set; }                   // Tên đối tác
    public string? CustomerEmail { get; set; }                  // Email đối tác
    public string? CustomerPhoneNo { get; set; }                // SĐT đối tác
    public string? PartyCode { get; set; }                      // Mã bên tham gia
    public string? UserNameSign { get; set; }                   // Tên người ký
    public string? UserEmail { get; set; }                      // Email người ký
    public string? UserPhone { get; set; }                      // SĐT người ký
    public string? UserToken { get; set; }                      // Token người ký
    public string? ChannelType { get; set; }                    // Kênh gửi (EMAIL/SMS/ZALO)
    public string Message { get; set; } = "OK";                 // OK | NG (BindData_SaveDraft_MultiContract_Result)
    public string? Detail { get; set; }                         // Mã lỗi V10 hoặc mô tả chi tiết
    public string FlagResult { get; set; } = "1";               // 0=lỗi tính toán, 1=thành công, 2=lỗi nghiệp vụ
    public DateTime CreatedAt { get; set; } = DateTime.Now;     // Thời gian ghi nhận kết quả
}

// ── Cấu hình Cổng gửi Email Brevo REST API v3 / SMTP (theo Org) ──────
public class EmailGatewayConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Provider { get; set; } = "BREVO";             // BREVO | SMTP
    public string? ApiKey { get; set; }                         // Brevo API Key (xkeysib-...) — không trả plain-text ra client
    public string? SenderEmail { get; set; }                    // Email người gửi đã xác thực trên Brevo
    public string? SenderName { get; set; }                     // Tên hiển thị người gửi
    public string? ReplyToEmail { get; set; }                   // Email nhận phản hồi
    public string? SmtpHost { get; set; }                       // Fallback SMTP host (nếu tự chạy ngoài Render Free)
    public int? SmtpPort { get; set; }                          // Fallback SMTP port
    public string? SmtpUser { get; set; }                       // Fallback SMTP user
    public string? SmtpPass { get; set; }                       // Fallback SMTP pass
    public string? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// ── Tọa độ Ô Chữ ký Chuẩn hóa (Shared MiniSign <-> MiniContract PDF Coordinate Fields) ─
public class DocumentSignatureField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int DocumentId { get; set; }                         // ContractId
    public int? RecipientId { get; set; }                       // ContractPartyId
    public string FieldKey { get; set; } = "";                  // ElementId / FieldId
    public string FieldType { get; set; } = "Signature";        // Signature | Initial | Date | Text | Stamp
    public int PageNo { get; set; } = 1;
    public double XRatio { get; set; }                          // 0..1 relative to PDF page width
    public double YRatio { get; set; }                          // 0..1 relative to PDF page height
    public double WidthRatio { get; set; } = 0.30;              // 0..1 relative to PDF page width
    public double HeightRatio { get; set; } = 0.08;             // 0..1 relative to PDF page height
    public bool Required { get; set; } = true;
    public string SignerRole { get; set; } = "PARTY_A";
    public string SignerName { get; set; } = "";
    public string Label { get; set; } = "Chữ ký điện tử";
    public string? TextValue { get; set; }
    public string? SignatureImageBase64 { get; set; }
    public string? CertSerial { get; set; }
    public DateTime? SignedAtUtc { get; set; }
    public string? ExternalMiniSignEnvelopeId { get; set; }
    public DateTime? SyncedToMiniSignAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Contract Document { get; set; } = null!;
}
