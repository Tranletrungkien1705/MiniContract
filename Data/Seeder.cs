using Microsoft.EntityFrameworkCore;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Data;

public static class Seeder
{
    private static readonly (string Name, string SqliteType, string PgType)[] ContractCols =
    [
        ("NetworkID", "TEXT", "text"),
        ("ContractCodeOS", "TEXT", "text"),
        ("FlagIsOS", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("ContractNo", "TEXT", "text"),
        ("ContractRefNo", "TEXT", "text"),
        ("TContractCode", "TEXT", "text"),
        ("TContracName", "TEXT", "text"),
        ("EffStatus", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("ContractDate", "TEXT", "timestamp"),
        ("EffDateStart", "TEXT", "timestamp"),
        ("EffDateEnd", "TEXT", "timestamp"),
        ("ApprAt", "TEXT", "timestamp"),
        ("ApprBy", "TEXT", "text"),
        ("ConfirmBy", "TEXT", "text"),
        ("CancelAt", "TEXT", "timestamp"),
        ("FinishedAt", "TEXT", "timestamp"),
        ("CurrencyCode", "TEXT NOT NULL DEFAULT 'VND'", "text NOT NULL DEFAULT 'VND'"),
        ("CurrencyName", "TEXT", "text"),
        ("CurrencyRate", "TEXT NOT NULL DEFAULT '1'", "numeric(18,4) NOT NULL DEFAULT 1"),
        ("ValExchange", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ValPaymented", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ValRemain", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ContractFileName", "TEXT", "text"),
        ("ContractFilePath", "TEXT", "text"),
        ("ContractFileVersion", "TEXT", "text"),
        ("FilePathActual", "TEXT", "text"),
        ("FlagContractAnnex", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagOrgCreate", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("FlagCreatePartnerSignFirst", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagCheckOrderSign", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagSysGenAccessKey", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagCheckOTP", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagElement", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagSendUserAll", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagActive", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("ChannelTypeContract", "TEXT", "text"),
        ("ChannelTypeOTP", "TEXT", "text"),
        ("ContractFinishReasonCode", "TEXT", "text"),
        ("ContractFinishReasonName", "TEXT", "text"),
        ("FinishDescription", "TEXT", "text"),
        ("ContractFinishReasonFilePath", "TEXT", "text"),
        ("ContractFinishReasonFilePathVersion", "TEXT", "text"),
        ("FinishFileDesc", "TEXT", "text"),
        ("NNTFullName", "TEXT", "text"),
        ("ContactName", "TEXT", "text"),
        ("UserNameCreate", "TEXT", "text"),
        ("PositionCreate", "TEXT", "text"),
        ("PhoneNoCreate", "TEXT", "text"),
        ("EMailCreate", "TEXT", "text"),
        ("SignType", "TEXT", "text"),
        ("SolutionCodeSignature", "TEXT", "text"),
        ("BatchGuid", "TEXT", "text"),
        ("ContractNoGenMode", "TEXT", "text"),
        ("TypefixCode", "TEXT", "text"),
        ("TypefixInput", "TEXT", "text"),
        ("SeqNumberLength", "INTEGER", "integer"),
        ("InfoToken", "TEXT", "text"),
        ("FlagContractAvailable", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("LUBy", "TEXT", "text"),
        ("UpdatedAt", "TEXT", "timestamp"),
        ("WorkflowStage", "TEXT NOT NULL DEFAULT 'Draft'", "text NOT NULL DEFAULT 'Draft'"),
        ("SigningMode", "TEXT NOT NULL DEFAULT 'SEQUENTIAL'", "text NOT NULL DEFAULT 'SEQUENTIAL'"),
        ("LegalReviewedBy", "TEXT", "text"),
        ("LegalReviewedAt", "TEXT", "timestamp"),
        ("LegalReviewNote", "TEXT", "text"),
        ("AmendedFromContractId", "INTEGER", "integer"),
        ("AmendmentNo", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("TerminationReason", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] PartyCols =
    [
        ("PartyCode", "TEXT", "text"),
        ("CustomerCodeSys", "TEXT", "text"),
        ("CustomerCode", "TEXT", "text"),
        ("CustomerName", "TEXT", "text"),
        ("CustomerAddress", "TEXT", "text"),
        ("CustomerWebsite", "TEXT", "text"),
        ("CustomerMobilePhone", "TEXT", "text"),
        ("ZaloUserID", "TEXT", "text"),
        ("BankCode", "TEXT", "text"),
        ("BankName", "TEXT", "text"),
        ("BankAccountNo", "TEXT", "text"),
        ("RepresentName", "TEXT", "text"),
        ("RepresentPosition", "TEXT", "text"),
        ("ValContract", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ValPaymented", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ValRemain", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("ValExchange", "TEXT NOT NULL DEFAULT '0'", "numeric(18,2) NOT NULL DEFAULT 0"),
        ("Description", "TEXT", "text"),
        ("Remark", "TEXT", "text"),
        ("FlagOrgCreate", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("ContractPartyStatus", "TEXT", "text"),
        ("UserToken", "TEXT", "text"),
        ("AccessKey", "TEXT", "text"),
        ("UserSignStatus", "TEXT", "text"),
        ("UserCodeSysSign", "TEXT", "text"),
        ("UserCodeSign", "TEXT", "text"),
        ("UserNameSign", "TEXT", "text"),
        ("UserEmail", "TEXT", "text"),
        ("UserPhone", "TEXT", "text"),
        ("UserZalo", "TEXT", "text"),
        ("SendDateUTC", "TEXT", "timestamp"),
        ("SendBy", "TEXT", "text"),
        ("FlagSendUser", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("ConfirmBy", "TEXT", "text"),
        ("SignDetailJson", "TEXT", "text"),
        ("FlagCheckPageSign", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagActive", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("SignPosition", "TEXT", "text"),
        ("EmailSend", "TEXT", "text"),
        ("SendEmailDTimeUTC", "TEXT", "timestamp"),
        ("SendEmailBy", "TEXT", "text"),
        ("FinishedBy", "TEXT", "text"),
        ("CancelBy", "TEXT", "text"),
        ("InfoToken", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] ElementCols =
    [
        ("UserCodeSysSign", "TEXT", "text"),
        ("ParamContractCode", "TEXT", "text"),
        ("DataType", "TEXT", "text"),
        ("PageWidth", "TEXT NOT NULL DEFAULT '595'", "numeric(10,2) NOT NULL DEFAULT 595"),
        ("PageHeight", "TEXT NOT NULL DEFAULT '842'", "numeric(10,2) NOT NULL DEFAULT 842"),
        ("ElementImageSpec", "TEXT", "text"),
        ("ElementImageName", "TEXT", "text"),
        ("ElementImageBGSpec", "TEXT", "text"),
        ("FlagIsFilePath", "TEXT", "text"),
        ("FontSize1", "TEXT", "text"),
        ("FontSize2", "TEXT", "text"),
        ("ElementOpSys", "TEXT", "text"),
        ("ElementBrowser", "TEXT", "text"),
        ("SignFrom", "TEXT", "text"),
        ("ElementIP", "TEXT", "text"),
        ("InfoToken", "TEXT", "text"),
        ("ConfirmDTimeUTC", "TEXT", "timestamp"),
        ("ElementJson", "TEXT", "text"),
        ("FlagActive", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] SendHistCols =
    [
        ("RefCode00", "TEXT", "text"),
        ("RefCode01", "TEXT", "text"),
        ("RefCode02", "TEXT", "text"),
        ("RefCode03", "TEXT", "text"),
        ("LUBy", "TEXT", "text"),
        ("UpdatedAt", "TEXT", "timestamp"),
        ("WorkflowStage", "TEXT NOT NULL DEFAULT 'Draft'", "text NOT NULL DEFAULT 'Draft'"),
        ("SigningMode", "TEXT NOT NULL DEFAULT 'SEQUENTIAL'", "text NOT NULL DEFAULT 'SEQUENTIAL'"),
        ("LegalReviewedBy", "TEXT", "text"),
        ("LegalReviewedAt", "TEXT", "timestamp"),
        ("LegalReviewNote", "TEXT", "text"),
        ("AmendedFromContractId", "INTEGER", "integer"),
        ("AmendmentNo", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("TerminationReason", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] ContractTypeCols =
    [
        ("NetworkID", "TEXT", "text"),
        ("Description", "TEXT", "text"),
        ("FlagActive", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("FlagGenContractNo", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("TypefixCode", "TEXT", "text"),
        ("TypefixInput", "TEXT", "text"),
        ("SeqNumberLength", "INTEGER", "integer"),
        ("FlagEmailContract", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("FlagSMSContract", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagZaloContract", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagEmailOTP", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
        ("FlagSMSOTP", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FlagZaloOTP", "INTEGER NOT NULL DEFAULT 0", "boolean NOT NULL DEFAULT false"),
        ("FormCodeEmailContract", "TEXT", "text"),
        ("FormCodeSMSContract", "TEXT", "text"),
        ("FormCodeContractUserID", "TEXT", "text"),
        ("FormCodeContractPhone", "TEXT", "text"),
        ("FormCodeEmailOTP", "TEXT", "text"),
        ("FormCodeSMSOTP", "TEXT", "text"),
        ("FormCodeZaloOTP", "TEXT", "text"),
        ("Remark", "TEXT", "text"),
        ("CreateBy", "TEXT", "text"),
        ("CreatedAt", "TEXT NOT NULL DEFAULT ''", "timestamp NOT NULL DEFAULT now()"),
        ("LUBy", "TEXT", "text"),
        ("UpdatedAt", "TEXT", "timestamp"),
        ("WorkflowStage", "TEXT NOT NULL DEFAULT 'Draft'", "text NOT NULL DEFAULT 'Draft'"),
        ("SigningMode", "TEXT NOT NULL DEFAULT 'SEQUENTIAL'", "text NOT NULL DEFAULT 'SEQUENTIAL'"),
        ("LegalReviewedBy", "TEXT", "text"),
        ("LegalReviewedAt", "TEXT", "timestamp"),
        ("LegalReviewNote", "TEXT", "text"),
        ("AmendedFromContractId", "INTEGER", "integer"),
        ("AmendmentNo", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("TerminationReason", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] CustomerCols =
    [
        ("CustomerSourceNameActual", "TEXT", "text"),
        ("CustomerAvatarName", "TEXT", "text"),
        ("CustomerAvatarPath", "TEXT", "text"),
        ("GovIDCardDate", "TEXT", "timestamp"),
        ("GovIDCardPlace", "TEXT", "text"),
        ("ListOfCustDynamicFieldValue", "TEXT", "text"),
        ("GLN", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] ParamContractElementCols =
    [
        ("LUBy", "TEXT", "text"),
        ("UpdatedAt", "TEXT", "timestamp"),
        ("LogLUDTimeUTC", "TEXT", "timestamp"),
        ("LogLUBy", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] SignatureCols =
    [
        ("ElementType", "TEXT", "text"),
        ("PageIdx", "INTEGER NOT NULL DEFAULT 1", "integer NOT NULL DEFAULT 1"),
        ("SigningReason", "TEXT", "text"),
        ("SerialNumberCA", "TEXT", "text"),
        ("CertIssuer", "TEXT", "text"),
        ("CertTaxCode", "TEXT", "text"),
        ("CertNotBefore", "TEXT", "timestamp"),
        ("CertNotAfter", "TEXT", "timestamp"),
        ("SignType", "TEXT", "text"),
        ("SignFrom", "TEXT", "text"),
        ("BatchGuid", "TEXT", "text"),
        ("SupplierCode", "TEXT", "text"),
        ("RemoteSignAgreementUUID", "TEXT", "text"),
        ("AuthenCode", "TEXT", "text"),
        ("SignatureImageBase64", "TEXT", "text"),
        ("SignMode", "TEXT", "text"),
    ];

    private static async Task SeedProductImagesAsync(AppDbContext db)
    {
        // Bảo đảm mọi Product đều có ít nhất 1 ảnh SVG data URI hợp lệ để <img> không bao giờ 404
        var productsMissingImage = await db.Products
            .Where(p => !db.ProductImages.Any(img => img.ProductId == p.Id && img.FlagActive))
            .ToListAsync();
        if (productsMissingImage.Count > 0)
        {
            foreach (var prod in productsMissingImage)
            {
                var bg = prod.ProductType == "SERVICE" ? "%230284c7" : prod.ProductType == "COMBO" ? "%237c3aed" : "%230d9488";
                var label = System.Net.WebUtility.HtmlEncode(prod.ProductCodeUser.Length > 20 ? prod.ProductCodeUser[..20] : prod.ProductCodeUser);
                var name = System.Net.WebUtility.HtmlEncode(prod.ProductName.Length > 26 ? prod.ProductName[..26] : prod.ProductName);
                var svgData = $"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='240' height='160'><rect width='240' height='160' rx='10' fill='{bg}'/><text x='50%25' y='44%25' fill='white' font-size='14' font-weight='bold' text-anchor='middle'>{label}</text><text x='50%25' y='64%25' fill='%23e2e8f0' font-size='11' text-anchor='middle'>{name}</text></svg>";
                db.ProductImages.Add(new ProductImage
                {
                    OrgId = prod.OrgId,
                    ProductId = prod.Id,
                    Idx = 0,
                    ProductCode = prod.ProductCode,
                    ProductImageName = $"{prod.ProductCodeUser}.svg",
                    ProductImagePath = svgData,
                    FlagIsImagePath = true,
                    FlagPrimaryImage = true,
                    FlagActive = true
                });
            }
            await db.SaveChangesAsync();
        }
    }

    /// <summary>Production chỉ tạo tài khoản khi có mật khẩu trong biến môi trường; máy dev dùng mật khẩu mẫu.</summary>
    private static string? SeedPassword(bool production, string sample)
    {
        var fromEnv = Environment.GetEnvironmentVariable("MINICONTRACT_SEED_PASSWORD");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;
        if (!production) return sample;
        Console.Error.WriteLine("[MiniContract] Không tạo tài khoản ban đầu: thiếu biến môi trường MINICONTRACT_SEED_PASSWORD.");
        return null;
    }

    public static async Task SeedAsync(AppDbContext db, bool production = false)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
        await TurboBSeeder.MigrateAsync(db);
        await TurboBWave2Seeder.MigrateAsync(db);
        await TurboBWave3Seeder.MigrateAsync(db);
        await TurboBWave4Seeder.MigrateAsync(db);
        await TurboBWave5Seeder.MigrateAsync(db);
        await EnterpriseClosureSeeder.MigrateAsync(db);
        await MasterCatalogSeeder.MigrateAsync(db);
        await NetworkProvisioningSeeder.MigrateAsync(db);
        await EnsureSubscriptionTablesAsync(db);
        await DunningAndWebhookSeeder.EnsureTablesAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Contract", ApiKey = "ctr_" + Guid.NewGuid().ToString("N") });
            await db.SaveChangesAsync();
        }

        if (!await db.ContractTypes.AnyAsync())
        {
            db.ContractTypes.AddRange(
                new ContractType
                {
                    NetworkID = "NET01",
                    Name = "Hợp đồng mua bán",
                    Code = "MB",
                    Description = "Hợp đồng mua bán hàng hóa, thiết bị thương mại",
                    FlagActive = true,
                    FlagGenContractNo = true,
                    TypefixCode = "PREFIX",
                    TypefixInput = "MB-2026-",
                    SeqNumberLength = 4,
                    FlagEmailContract = true,
                    FlagSMSContract = false,
                    FlagZaloContract = false,
                    FlagEmailOTP = true,
                    FlagSMSOTP = true,
                    FlagZaloOTP = false,
                    FormCodeEmailContract = "MAIL_HD_DEFAULT",
                    FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                    FormCodeSMSOTP = "SMS_OTP_DEFAULT",
                    BodyTemplate = "ĐIỀU 1: ĐỐI TƯỢNG HỢP ĐỒNG — Bên bán cam kết cung cấp hàng hóa, thiết bị thương mại đúng chủng loại, xuất xứ, chất lượng và tiêu chuẩn kỹ thuật theo bảng kê đính kèm.\nĐIỀU 2: THANH TOÁN & BẢO HÀNH — Bên mua thanh toán chuyển khoản theo tiến độ nghiệm thu; Bên bán cung cấp hóa đơn GTGT điện tử hợp lệ và bảo hành chính hãng tối thiểu 12 tháng.\nĐIỀU 3: BẢO MẬT & KÝ KẾT ĐIỆN TỬ — Hai bên tuân thủ NĐ 13/2023/NĐ-CP về bảo vệ dữ liệu cá nhân và Luật Giao dịch điện tử 20/2023/QH15.",
                    CreateBy = "seed"
                },
                new ContractType
                {
                    NetworkID = "NET01",
                    Name = "Hợp đồng đại lý",
                    Code = "DL",
                    Description = "Hợp đồng ủy quyền đại lý phân phối sản phẩm khu vực",
                    FlagActive = true,
                    FlagGenContractNo = true,
                    TypefixCode = "PREFIX",
                    TypefixInput = "DL/2026/",
                    SeqNumberLength = 4,
                    FlagEmailContract = true,
                    FlagSMSContract = true,
                    FlagZaloContract = true,
                    FlagEmailOTP = true,
                    FlagSMSOTP = true,
                    FlagZaloOTP = false,
                    FormCodeEmailContract = "MAIL_HD_DAILY",
                    FormCodeSMSContract = "SMS_HD_DAILY",
                    FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                    BodyTemplate = "ĐIỀU 1: PHẠM VI ỦY QUYỀN ĐẠI LÝ — Bên A bổ nhiệm Bên B làm đại lý phân phối sản phẩm chính hãng theo khu vực địa lý và chỉ tiêu doanh số thỏa thuận.\nĐIỀU 2: CHÍNH SÁCH CHIẾT KHẤU & THANH TOÁN — Chiết khấu đại lý và công nợ đối soát định kỳ hàng tháng qua chuyển khoản ngân hàng.\nĐIỀU 3: BẢO MẬT & HIỆU LỰC ĐIỆN TỬ — Tuân thủ NĐ 13/2023/NĐ-CP và có giá trị pháp lý như bản giấy theo Luật Giao dịch điện tử 20/2023/QH15.",
                    CreateBy = "seed"
                },
                new ContractType
                {
                    NetworkID = "NET01",
                    Name = "Hợp đồng dịch vụ",
                    Code = "DV",
                    Description = "Hợp đồng cung cấp dịch vụ phần mềm & triển khai",
                    FlagActive = true,
                    FlagGenContractNo = true,
                    TypefixCode = "POSTFIX",
                    TypefixInput = "/DV-HTC",
                    SeqNumberLength = 4,
                    FlagEmailContract = true,
                    FlagEmailOTP = true,
                    FormCodeEmailContract = "MAIL_HD_DEFAULT",
                    FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                    BodyTemplate = "ĐIỀU 1: PHẠM VI DỊCH VỤ PHẦN MỀM — Bên cung cấp thực hiện triển khai, cấu hình, vận hành và bảo trì hệ thống phần mềm theo đúng cam kết SLA 99,9%.\nĐIỀU 2: NGHIỆM THU & THANH TOÁN — Hai bên ký biên bản nghiệm thu điện tử làm căn cứ xuất hóa đơn và thanh toán chuyển khoản trong 07 ngày làm việc.\nĐIỀU 3: BẢO MẬT DỮ LIỆU (NĐ 13/2023/NĐ-CP) — Tuyệt đối bảo mật thông tin, tài khoản và dữ liệu cá nhân trong suốt thời hạn hợp đồng và 03 năm sau khi kết thúc.",
                    CreateBy = "seed"
                },
                new ContractType
                {
                    NetworkID = "NET01",
                    Name = "Hợp đồng lao động",
                    Code = "LD",
                    Description = "Hợp đồng lao động xác định thời hạn / không xác định thời hạn",
                    FlagActive = true,
                    FlagGenContractNo = false,
                    FlagEmailContract = true,
                    FlagEmailOTP = true,
                    FlagSMSOTP = true,
                    FormCodeEmailContract = "MAIL_HD_LD",
                    FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                    BodyTemplate = "ĐIỀU 1: CÔNG VIỆC, ĐỊA ĐIỂM & THỜI HẠN — Người sử dụng lao động và Người lao động thỏa thuận vị trí công việc, chế độ làm việc và thời hạn hợp đồng theo Bộ luật Lao động 2019.\nĐIỀU 2: TIỀN LƯƠNG, PHỤ CẤP & BHXH — Chi trả lương đúng hạn qua tài khoản ngân hàng, tham gia đầy đủ BHXH, BHYT, BHTN theo quy định.\nĐIỀU 3: BẢO MẬT & KÝ ĐIỆN TỬ — Cam kết bảo mật thông tin doanh nghiệp, dữ liệu cá nhân theo NĐ 13/2023/NĐ-CP và hiệu lực theo Luật Giao dịch điện tử 20/2023/QH15.",
                    CreateBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.Contracts.AnyAsync())
        {
            var types = await db.ContractTypes.OrderBy(t => t.Id).ToListAsync();
            int n = 0;
            Contract C(string title, int typeIdx, decimal value, ContractStatus status,
                (string name, PartyRole role, string email, string taxCode, bool signed)[] parties)
            {
                n++;
                var code = $"HD{DateTime.Now:yyMM}-{n:D4}";
                var typeObj = types[typeIdx];
                var c = new Contract
                {
                    Code = code,
                    ContractNo = $"{typeObj.Code}-{DateTime.Now:yyyy}-{n:D4}",
                    TContractCode = $"MAU-{typeObj.Code}-01",
                    TContracName = $"Mẫu {typeObj.Name}",
                    Title = title,
                    TypeId = typeObj.Id,
                    Body = typeObj.BodyTemplate ?? "",
                    Value = value,
                    CurrencyCode = "VND",
                    CurrencyName = "Việt Nam Đồng",
                    CurrencyRate = 1m,
                    ValExchange = value,
                    ValPaymented = status == ContractStatus.Completed ? value : 0m,
                    ValRemain = status == ContractStatus.Completed ? 0m : value,
                    Status = status,
                    EffStatus = status == ContractStatus.Completed ? EffStatus.Finished : EffStatus.Processing,
                    ContractDate = DateTime.Now.Date.AddDays(-n * 2),
                    EffDateStart = DateTime.Now.Date.AddDays(-n * 2),
                    EffDateEnd = DateTime.Now.Date.AddYears(1),
                    ContractFileName = $"{code}.pdf",
                    ContractFilePath = $"/Contract/Pdf/{n}",
                    ContractFileVersion = "1.0",
                    FlagOrgCreate = true,
                    FlagCheckOrderSign = n == 3,
                    FlagSysGenAccessKey = n == 3,
                    FlagElement = true,
                    FlagActive = true,
                    ChannelTypeContract = "EMAIL",
                    ChannelTypeOTP = "EMAIL",
                    SignType = "USBTOKEN",
                    NNTFullName = "Công ty HTC",
                    ContactName = "Phòng Pháp chế",
                    UserNameCreate = "Quản trị viên",
                    PositionCreate = "Chuyên viên HĐ",
                    PhoneNoCreate = "0901000001",
                    EMailCreate = "htc@corp.vn",
                    CreatedBy = "seed",
                    CreatedAt = DateTime.Now.AddDays(-n * 2),
                    SentAt = status >= ContractStatus.Sent ? DateTime.Now.AddDays(-n) : null,
                    CompletedAt = status == ContractStatus.Completed ? DateTime.Now.AddDays(-n + 1) : null,
                    FinishedAt = status == ContractStatus.Completed ? DateTime.Now.AddDays(-n + 1) : null
                };
                int order = 1;
                foreach (var p in parties)
                {
                    var pCode = p.role == PartyRole.PartyA ? "PARTY_A" : $"PARTY_B{order - 1}";
                    c.Parties.Add(new ContractParty
                    {
                        Name = p.name,
                        CustomerName = p.name,
                        PartyCode = pCode,
                        CustomerCode = $"KH-{n:D2}{order}",
                        TaxCode = p.taxCode,
                        Email = p.email,
                        Phone = $"0902000{n}{order}",
                        Role = p.role,
                        SignOrder = order++,
                        HasSigned = p.signed,
                        SignedAt = p.signed ? DateTime.Now.AddDays(-n + 1) : null,
                        FlagOrgCreate = p.role == PartyRole.PartyA,
                        ContractPartyStatus = p.signed ? "CONFIRMED" : (status >= ContractStatus.Sent ? "ONPROCESS" : "PENDING"),
                        UserSignStatus = p.signed ? "CONFIRMED" : "PENDING",
                        ValContract = value,
                        ValExchange = value,
                        ValPaymented = p.signed ? value : 0m,
                        ValRemain = p.signed ? 0m : value,
                        RepresentName = p.name,
                        RepresentPosition = p.role == PartyRole.PartyA ? "Giám đốc" : "Đại diện pháp luật",
                        AccessKey = c.FlagSysGenAccessKey ? $"AK{n:D2}{order}99" : null
                    });
                }
                c.Files.Add(new ContractFile
                {
                    Idx = 1,
                    ContractFileName = $"PhuLuc-{code}.pdf",
                    ContractFilePath = $"/Contract/Pdf/{n}",
                    ContractFileDesc = "Bảng phụ lục điều khoản chi tiết",
                    RefDocType = "ANNEX",
                    FlagPublic = true,
                    FlagActive = true
                });
                int elIdx = 1;
                foreach (var p in parties)
                {
                    c.Elements.Add(new ContractElement
                    {
                        ElementId = $"EL-{n}-{elIdx}",
                        PartyCode = p.role == PartyRole.PartyA ? "PARTY_A" : $"PARTY_B{elIdx - 1}",
                        ElementType = "DIGITAL",
                        ElementCode = $"SIGN_{elIdx}",
                        ElementName = $"Chữ ký số — {p.name}",
                        PageIdx = 1,
                        ElementX = 60 + (elIdx - 1) * 260,
                        ElementY = 640,
                        ElementWidth = 180,
                        ElementHeight = 60,
                        ElementSignStatus = p.signed ? "CONFIRMED" : "PENDING",
                        TimeOfSigning = p.signed ? DateTime.Now.AddDays(-n + 1) : null,
                        ConfirmBy = p.signed ? p.name : null,
                        SignTypeCTS = p.signed ? "USBTOKEN" : null,
                        SerialNumberCA = p.signed ? $"SN-DEMO-{n:D4}-{elIdx}" : null,
                        SigningReason = p.signed ? "Đồng ý toàn bộ nội dung hợp đồng" : null
                    });
                    elIdx++;
                }
                return c;
            }

            db.Contracts.AddRange(
                C("Mua bán 100 xe máy Honda", 0, 250_000_000, ContractStatus.Completed,
                    [("Công ty HTC", PartyRole.PartyA, "htc@corp.vn", "0100112233", true), ("Đại lý Minh Anh", PartyRole.PartyB, "minhanh@dl.vn", "0300445566", true)]),
                C("Đại lý phân phối khu vực Miền Nam", 1, 0, ContractStatus.PartiallySigned,
                    [("Công ty HTC", PartyRole.PartyA, "htc@corp.vn", "0100112233", true), ("Đại lý Phương Nam", PartyRole.PartyB, "pn@dl.vn", "0300778899", false)]),
                C("Dịch vụ bảo trì hệ thống 2026", 2, 120_000_000, ContractStatus.Sent,
                    [("Công ty HTC", PartyRole.PartyA, "htc@corp.vn", "0100112233", false), ("TNHH Giải pháp ABC", PartyRole.PartyB, "abc@sol.vn", "0109988776", false)]),
                C("Hợp đồng lao động - NV Kinh doanh", 3, 15_000_000, ContractStatus.Draft,
                    [("Công ty HTC", PartyRole.PartyA, "hr@corp.vn", "0100112233", false), ("Nguyễn Văn A", PartyRole.PartyB, "vana@gmail.com", "001095001234", false)])
            );
            await db.SaveChangesAsync();
        }

        // Đảm bảo mọi bên đã ký (HasSigned=true) đều có bản ghi ContractSignature X.509 RSA-SHA256 để PDF hiển thị dấu chữ ký điện tử hợp lệ
        if (!await db.Signatures.AnyAsync())
        {
            var signedParties = await db.Parties
                .Include(p => p.Contract)
                .Where(p => p.HasSigned)
                .ToListAsync();
            if (signedParties.Count > 0)
            {
                var sigSvc = new SignatureService();
                var cert = sigSvc.GetCertificateInfo();
                foreach (var p in signedParties)
                {
                    var (sv, subj) = sigSvc.SignContract(p.ContractId, p.Contract.Title, p.Contract.Body, p.Name);
                    db.Signatures.Add(new ContractSignature
                    {
                        ContractId = p.ContractId,
                        PartyId = p.Id,
                        Method = SignMethod.DigitalCertificate,
                        SignerName = string.IsNullOrWhiteSpace(p.RepresentName) ? p.Name : p.RepresentName!,
                        CertSubject = subj,
                        SignatureValue = sv,
                        SignedAt = p.SignedAt ?? DateTime.Now,
                        ElementType = "DIGITAL",
                        PageIdx = 1,
                        SigningReason = "Đồng ý toàn bộ nội dung hợp đồng điện tử",
                        SerialNumberCA = cert.SerialNumber,
                        CertIssuer = cert.Issuer,
                        CertTaxCode = p.TaxCode,
                        CertNotBefore = cert.NotBefore,
                        CertNotAfter = cert.NotAfter,
                        SignType = "USBTOKEN",
                        SignFrom = "WEB",
                        SignMode = "CKS"
                    });
                }
                await db.SaveChangesAsync();
            }
        }

        await SeedWave2Async(db);
        await SeedWave3Async(db, production);
        await SeedWave5Async(db);
        await SeedWave6Async(db);
        await SeedWave7Async(db);
        await TurboBSeeder.SeedAsync(db);
        await TurboBWave2Seeder.SeedAsync(db);
        await TurboBWave3Seeder.SeedAsync(db);
        await TurboBWave4Seeder.SeedAsync(db);
        await TurboBWave5Seeder.SeedAsync(db);
        await SeedProductImagesAsync(db); // sau Wave 5 vì Wave 5 còn thêm hàng hóa
        await EnterpriseClosureSeeder.SeedAsync(db);
        await MasterCatalogSeeder.SeedAsync(db);
        await NetworkProvisioningSeeder.SeedAsync(db);
        await SeedSubscriptionBillingAsync(db);
        await DunningAndWebhookSeeder.SeedAsync(db);
        await ReplaceGuessableSignTokensAsync(db);
    }

    /// <summary>Mã ký do dữ liệu mẫu đặt (TK-1-2, TOK-B-01...) đoán được, trong khi trang ký không cần đăng nhập: thay bằng mã ngẫu nhiên.</summary>
    public static async Task ReplaceGuessableSignTokensAsync(AppDbContext db)
    {
        // shortcut: đọc mã ký của mọi bên ký mỗi lần khởi động, đổi sang cột đánh dấu khi có trên vài trăm nghìn bên ký.
        var tokens = await db.Parties.IgnoreQueryFilters().AsNoTracking().Where(p => p.UserToken != null).Select(p => new { p.Id, p.UserToken }).ToListAsync();
        foreach (var id in tokens.Where(t => !System.Text.RegularExpressions.Regex.IsMatch(t.UserToken!, "^TK-[0-9A-Fa-f]{10,32}$")).Select(t => t.Id))
        {
            var party = await db.Parties.IgnoreQueryFilters().FirstAsync(p => p.Id == id);
            var old = party.UserToken;
            party.UserToken = "TK-" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
            foreach (var h in await db.ContractSendHists.IgnoreQueryFilters().Where(h => h.ContractId == party.ContractId && h.UserToken == old).ToListAsync())
                h.UserToken = party.UserToken;
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedWave2Async(AppDbContext db)
    {
        if (!await db.ProductTypeMasters.AnyAsync())
        {
            db.ProductTypeMasters.AddRange(
                new ProductTypeMaster { ProductType = "PRODUCT", ProductTypeName = "Sản phẩm", FlagActive = true },
                new ProductTypeMaster { ProductType = "SERVICE", ProductTypeName = "Dịch vụ", FlagActive = true },
                new ProductTypeMaster { ProductType = "COMBO", ProductTypeName = "Combo", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ProductGroups.AnyAsync())
        {
            db.ProductGroups.AddRange(
                new ProductGroup { ProductGrpCode = "GRP-ROOT", ProductGrpCodeParent = null, ProductGrpName = "Tất cả hàng hóa", ProductGrpLevel = 0, FlagActive = true },
                new ProductGroup { ProductGrpCode = "GRP-TB", ProductGrpCodeParent = "GRP-ROOT", ProductGrpName = "Thiết bị phần cứng", ProductGrpLevel = 1, FlagActive = true },
                new ProductGroup { ProductGrpCode = "GRP-PM", ProductGrpCodeParent = "GRP-ROOT", ProductGrpName = "Phần mềm & Dịch vụ số", ProductGrpLevel = 1, FlagActive = true },
                new ProductGroup { ProductGrpCode = "GRP-CKS", ProductGrpCodeParent = "GRP-PM", ProductGrpName = "Chữ ký số & HSM", ProductGrpLevel = 2, FlagActive = true },
                new ProductGroup { ProductGrpCode = "GRP-VT", ProductGrpCodeParent = "GRP-ROOT", ProductGrpName = "Vật tư phụ kiện", ProductGrpLevel = 1, FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ProductBrands.AnyAsync())
        {
            db.ProductBrands.AddRange(
                new ProductBrand { BrandCode = "HTC", BrandName = "HTC Solutions", Remark = "Thương hiệu nội bộ", FlagActive = true },
                new ProductBrand { BrandCode = "QCONTRACT", BrandName = "QContract eSign", Remark = "Giải pháp hợp đồng điện tử", FlagActive = true },
                new ProductBrand { BrandCode = "HONDA", BrandName = "Honda VN", Remark = "Đối tác xe máy", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.VatRates.AnyAsync())
        {
            db.VatRates.AddRange(
                new VatRate { VATRateCode = "KCT", VATRate = 0m, VATDesc = "Không chịu thuế", FlagActive = true },
                new VatRate { VATRateCode = "0", VATRate = 0m, VATDesc = "0%", FlagActive = true },
                new VatRate { VATRateCode = "5", VATRate = 5m, VATDesc = "5%", FlagActive = true },
                new VatRate { VATRateCode = "8", VATRate = 8m, VATDesc = "8%", FlagActive = true },
                new VatRate { VATRateCode = "10", VATRate = 10m, VATDesc = "10%", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ProductAttributes.AnyAsync())
        {
            db.ProductAttributes.AddRange(
                new ProductAttribute { AttributeCode = "COLOR", AttributeName = "Màu sắc", FlagActive = true },
                new ProductAttribute { AttributeCode = "SIZE", AttributeName = "Kích thước", FlagActive = true },
                new ProductAttribute { AttributeCode = "DURATION", AttributeName = "Thời hạn gói", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ProductDynamicFields.AnyAsync())
        {
            db.ProductDynamicFields.AddRange(
                new ProductDynamicField { Code = "WARRANTY", Title = "Thời gian bảo hành", ControlType = 1, DataType = 1, DefaultValue = "12 tháng", FlagActive = true },
                new ProductDynamicField { Code = "ORIGIN_NOTE", Title = "Chứng nhận CO/CQ", ControlType = 1, DataType = 1, DefaultValue = "Có đầy đủ", FlagActive = true },
                new ProductDynamicField { Code = "SLA_HOURS", Title = "Cam kết SLA (giờ)", ControlType = 1, DataType = 2, DefaultValue = "4", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var p1 = new Product
            {
                NetworkID = "NET01",
                ProductCode = "PRD-2026-0001",
                ProductCodeRoot = "PRD-2026-0001",
                ProductCodeBase = "PRD-2026-0001",
                ProductLevelSys = "ROOTPRD",
                ProductCodeUser = "USB-TOKEN-PRO",
                ProductBarCode = "8938500001001",
                ProductName = "Thiết bị USB Token ký số doanh nghiệp",
                ProductNameEN = "Enterprise Digital Signature USB Token",
                ProductType = "PRODUCT",
                ProductTypeName = "Sản phẩm",
                ProductGrpCode = "GRP-CKS",
                ProductGrpName = "Chữ ký số & HSM",
                BrandCode = "QCONTRACT",
                BrandName = "QContract eSign",
                UnitCode = "Cái",
                ValConvert = 1m,
                FlagBuy = true,
                FlagSell = true,
                UPBuy = 350_000m,
                UPSell = 550_000m,
                VATRateCode = "10",
                VATRate = 10m,
                QtyMinSt = 10m,
                QtyEffSt = 50m,
                QtyMaxSt = 200m,
                FlagSerial = true,
                ProductOrigin = "Việt Nam",
                ProductStd = "FIPS 140-2 Level 3",
                ProductExpiry = "36 tháng",
                ProductQuyCach = "Hộp 1 thiết bị USB-A",
                ListOfPrdDynamicFieldValue = "{\"WARRANTY\":\"24 tháng\",\"ORIGIN_NOTE\":\"CO/CQ chính hãng\"}",
                Remark = "Thiết bị ký số chuẩn PKCS#11 cho hợp đồng điện tử",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-5)
            };
            p1.Attributes.Add(new ProductAttributeValue { ProductCode = p1.ProductCode, AttributeCode = "COLOR", AttributeName = "Màu sắc", AttributeValue = "Xanh dương" });
            p1.Attributes.Add(new ProductAttributeValue { ProductCode = p1.ProductCode, AttributeCode = "DURATION", AttributeName = "Thời hạn gói", AttributeValue = "3 năm" });
            p1.Files.Add(new ProductFile { Idx = 0, ProductCode = p1.ProductCode, ProductFileName = "HDSD-USB-Token.pdf", ProductFilePath = "/docs/HDSD-USB-Token.pdf", ProductFileSpec = "application/pdf", ProductFileDesc = "Hướng dẫn cài đặt driver", FlagIsFilePath = true, FlagActive = true });
            p1.Images.Add(new ProductImage { Idx = 0, ProductCode = p1.ProductCode, ProductImageName = "usb-token.svg", ProductImagePath = "data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='240' height='160'><rect width='240' height='160' fill='%230d9488'/><text x='50%' y='50%' fill='white' font-size='18' text-anchor='middle' dominant-baseline='middle'>USB TOKEN PRO</text></svg>", FlagIsImagePath = true, FlagPrimaryImage = true, FlagActive = true });

            var p1Box = new Product
            {
                NetworkID = "NET01",
                ProductCode = "PRD-2026-0001-L2-1",
                ProductCodeRoot = "PRD-2026-0001",
                ProductCodeBase = "PRD-2026-0001",
                ProductLevelSys = "L2PRD",
                ProductCodeUser = "USB-TOKEN-PRO-HOP10",
                ProductName = "Thiết bị USB Token ký số doanh nghiệp (Hộp 10)",
                ProductType = "PRODUCT",
                ProductTypeName = "Sản phẩm",
                ProductGrpCode = "GRP-CKS",
                ProductGrpName = "Chữ ký số & HSM",
                BrandCode = "QCONTRACT",
                BrandName = "QContract eSign",
                UnitCode = "Hộp 10",
                ValConvert = 10m,
                FlagBuy = true,
                FlagSell = true,
                UPBuy = 3_300_000m,
                UPSell = 5_200_000m,
                VATRateCode = "10",
                VATRate = 10m,
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-5)
            };

            var p2 = new Product
            {
                NetworkID = "NET01",
                ProductCode = "PRD-2026-0002",
                ProductCodeRoot = "PRD-2026-0002",
                ProductCodeBase = "PRD-2026-0002",
                ProductLevelSys = "ROOTPRD",
                ProductCodeUser = "DV-ESIGN-1000",
                ProductName = "Gói dịch vụ 1.000 hợp đồng điện tử",
                ProductType = "SERVICE",
                ProductTypeName = "Dịch vụ",
                ProductGrpCode = "GRP-PM",
                ProductGrpName = "Phần mềm & Dịch vụ số",
                BrandCode = "QCONTRACT",
                BrandName = "QContract eSign",
                UnitCode = "Gói",
                ValConvert = 1m,
                FlagBuy = false,
                FlagSell = true,
                UPBuy = 0m,
                UPSell = 4_500_000m,
                VATRateCode = "KCT",
                VATRate = 0m,
                ListOfPrdDynamicFieldValue = "{\"SLA_HOURS\":\"2\"}",
                Remark = "Áp dụng không giới hạn người dùng nội bộ",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-3)
            };

            var p3 = new Product
            {
                NetworkID = "NET01",
                ProductCode = "PRD-2026-0003",
                ProductCodeRoot = "PRD-2026-0003",
                ProductCodeBase = "PRD-2026-0003",
                ProductLevelSys = "ROOTPRD",
                ProductCodeUser = "COMBO-KHOI-NGHIEP",
                ProductName = "Combo Khởi nghiệp (USB Token + 500 HĐĐT)",
                ProductType = "COMBO",
                ProductTypeName = "Combo",
                ProductGrpCode = "GRP-PM",
                ProductGrpName = "Phần mềm & Dịch vụ số",
                BrandCode = "HTC",
                BrandName = "HTC Solutions",
                UnitCode = "Bộ",
                ValConvert = 1m,
                FlagBuy = false,
                FlagSell = true,
                UPBuy = 1_200_000m,
                UPSell = 2_900_000m,
                VATRateCode = "8",
                VATRate = 8m,
                Remark = "Gói combo ưu đãi doanh nghiệp mới thành lập",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-1)
            };

            db.Products.AddRange(p1, p1Box, p2, p3);
            await db.SaveChangesAsync();
        }

        if (!await db.FinishedContractReasons.AnyAsync())
        {
            db.FinishedContractReasons.AddRange(
                new FinishedContractReason { ContractFinishReasonCode = "F01", ContractFinishReasonName = "Hoàn thành nghĩa vụ hợp đồng", FinishType = "FINISHED", FinishDescription = "Các bên đã hoàn tất nghiệm thu và thanh toán.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F02", ContractFinishReasonName = "Thỏa thuận chấm dứt trước hạn", FinishType = "STOPPED", FinishDescription = "Hai bên thống nhất lập biên bản thanh lý trước hạn.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F03", ContractFinishReasonName = "Hết thời hạn hiệu lực", FinishType = "FINISHED", FinishDescription = "Hợp đồng tự động hết hiệu lực theo điều khoản thời gian.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F04", ContractFinishReasonName = "Đơn phương chấm dứt do vi phạm", FinishType = "STOPPED", FinishDescription = "Một bên vi phạm nghĩa vụ cơ bản của hợp đồng.", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.ContractAttributes.AnyAsync())
        {
            db.ContractAttributes.AddRange(
                new ContractAttribute { AttributeContractCode = "ATTR_CONTRACTNO", AttributeName = "Số hợp đồng", DefaultValues = "HD-2026-0001", FlagActive = true },
                new ContractAttribute { AttributeContractCode = "ATTR_PARTY_B", AttributeName = "Tên đơn vị đối tác", DefaultValues = "Công ty TNHH Giải pháp ABC", FlagActive = true },
                new ContractAttribute { AttributeContractCode = "ATTR_MST_B", AttributeName = "Mã số thuế đối tác", DefaultValues = "0109988776", FlagActive = true },
                new ContractAttribute { AttributeContractCode = "ATTR_VAL", AttributeName = "Tổng giá trị hợp đồng", DefaultValues = "120,000,000 VND", FlagActive = true });
            await db.SaveChangesAsync();
        }

        var firstContract = await db.Contracts.Include(c => c.Parties).OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (firstContract != null)
        {
            if (!await db.ContractCheckers.AnyAsync())
            {
                db.ContractCheckers.AddRange(
                    new ContractChecker { ContractId = firstContract.Id, ContractCode = firstContract.Code, UserCode = "phapche01", Idx = 1, UserName = "Trần Minh Pháp", Email = "phapche@corp.vn", Position = "Trưởng phòng Pháp chế", FlagChecker = true, FlagCheck = true, FlagSeq = true, CheckDTimeUTC = DateTime.Now.AddDays(-2) },
                    new ContractChecker { ContractId = firstContract.Id, ContractCode = firstContract.Code, UserCode = "giamdoc01", Idx = 2, UserName = "Lê Hoàng Giám", Email = "giamdoc@corp.vn", Position = "Tổng Giám đốc", FlagChecker = false, FlagCheck = false, FlagSeq = true });
                await db.SaveChangesAsync();
            }
            if (!await db.ContractUserAccesses.AnyAsync())
            {
                db.ContractUserAccesses.AddRange(
                    new ContractUserAccess { ContractId = firstContract.Id, ContractCode = firstContract.Code, UserCode = "ketoan01", UserName = "Nguyễn Thu Kế", EMail = "ketoan@corp.vn" },
                    new ContractUserAccess { ContractId = firstContract.Id, ContractCode = firstContract.Code, UserCode = "kinhdoanh01", UserName = "Phạm Văn Kinh", EMail = "kd@corp.vn" });
                await db.SaveChangesAsync();
            }
            if (!await db.ContractSendHists.AnyAsync())
            {
                var pB = firstContract.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? firstContract.Parties.FirstOrDefault();
                if (pB != null)
                {
                    db.ContractSendHists.Add(new ContractSendHist
                    {
                        ContractId = firstContract.Id,
                        ContractCode = firstContract.Code,
                        PartyCode = pB.PartyCode ?? "PARTY_B1",
                        UserToken = pB.UserToken ?? $"TK-{pB.Id}",
                        UserName = pB.Name,
                        DTimeSend = DateTime.Now.AddDays(-1),
                        ChannelType = "EMAIL",
                        BulletinType = "CONTRACT",
                        InfoReceive = pB.Email ?? "partner@corp.vn",
                        PartyName = pB.CustomerName ?? pB.Name,
                        Remark = "Gửi lần đầu khi phát hành hợp đồng"
                    });
                    await db.SaveChangesAsync();
                }
            }
        }
    }

    private static async Task SeedWave3Async(AppDbContext db, bool production)
    {
        if (!await db.OrgBranches.AnyAsync())
        {
            var b1 = new OrgBranch
            {
                OrgCode = "0100112233",
                NetworkID = "NET01",
                MST = "0100112233",
                NNTFullName = "Công ty Cổ phần Giải pháp HTC",
                NNTShortName = "HTC Corp",
                NNTAddress = "Số 18 Tam Trinh, Hai Bà Trưng, Hà Nội",
                NNTPhone = "02439990001",
                NNTMobile = "0901000001",
                ProvinceCode = "01",
                ProvinceName = "Thành phố Hà Nội",
                DistrictCode = "007",
                DistrictName = "Quận Hai Bà Trưng",
                AreaCode = "MB",
                AreaName = "Miền Bắc",
                BizType = "DN",
                PresentBy = "Nguyễn Hoàng Minh",
                NNTPosition = "Tổng Giám đốc",
                PresentIDNo = "001085001122",
                PresentIDType = "CCCD",
                GovTaxID = "10100",
                ContactName = "Phòng Pháp chế",
                ContactPhone = "0901000001",
                ContactEmail = "htc@corp.vn",
                Website = "https://htc.corp.vn",
                AccNo = "19001122334455",
                AccHolder = "CONG TY CP GIAI PHAP HTC",
                BankName = "Vietcombank — CN Sở Giao Dịch",
                SignType = "USBTOKEN",
                CANumber = "5401-0001-9988-7766",
                CAOrg = "VNPT-CA",
                CAEffDTimeUTCStart = new DateTime(2025, 1, 1),
                CAEffDTimeUTCEnd = new DateTime(2028, 1, 1),
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-30)
            };
            var b2 = new OrgBranch
            {
                OrgCode = "0100112233-001",
                NetworkID = "NET01",
                MST = "0100112233-001",
                MSTParent = "0100112233",
                NNTFullName = "Chi nhánh HTC Miền Nam",
                NNTShortName = "HTC HCM",
                NNTAddress = "Tầng 8, Tòa nhà Pearl Plaza, Bình Thạnh, TP.HCM",
                NNTPhone = "02838880002",
                NNTMobile = "0902000002",
                ProvinceCode = "79",
                ProvinceName = "Thành phố Hồ Chí Minh",
                DistrictCode = "765",
                DistrictName = "Quận Bình Thạnh",
                AreaCode = "MN",
                AreaName = "Miền Nam",
                BizType = "CN",
                PresentBy = "Trần Quốc Bảo",
                NNTPosition = "Giám đốc Chi nhánh",
                PresentIDNo = "079088002233",
                PresentIDType = "CCCD",
                ContactName = "Lê Thị Hương",
                ContactPhone = "0902000002",
                ContactEmail = "hcm@corp.vn",
                Website = "https://htc.corp.vn",
                SignType = "REMOTE",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-15)
            };
            db.OrgBranches.AddRange(b1, b2);
            await db.SaveChangesAsync();

            db.OrgSignConfigs.AddRange(
                new OrgSignConfig
                {
                    OrgBranchId = b1.Id,
                    OrgCode = b1.OrgCode,
                    NetworkID = "NET01",
                    SignType = "USBTOKEN",
                    CANumber = "5401-0001-9988-7766",
                    CAOrg = "VNPT-CA",
                    CAEffDTimeUTCStart = new DateTime(2025, 1, 1),
                    CAEffDTimeUTCEnd = new DateTime(2028, 1, 1),
                    FlagActive = true,
                    CreateBy = "seed"
                },
                new OrgSignConfig
                {
                    OrgBranchId = b1.Id,
                    OrgCode = b1.OrgCode,
                    NetworkID = "NET01",
                    SignType = "SERVER",
                    CANumber = "SRV-9900-1122",
                    CAOrg = "Viettel-CA HSM",
                    CAEffDTimeUTCStart = new DateTime(2025, 6, 1),
                    CAEffDTimeUTCEnd = new DateTime(2027, 6, 1),
                    ServerSignFilePath = "/certs/htc-server-sign.pfx",
                    ServerSignPassword = "******",
                    FlagActive = true,
                    CreateBy = "seed"
                },
                new OrgSignConfig
                {
                    OrgBranchId = b2.Id,
                    OrgCode = b2.OrgCode,
                    NetworkID = "NET01",
                    SignType = "REMOTE",
                    SupplierCode = "VNPT-SMARTCA",
                    RemoteSignAgreementUUID = "agr-hcm-9988-7766",
                    RemoteSignPassCode = "123456",
                    AuthenCode = "EXPLICIT/PIN",
                    FlagActive = true,
                    CreateBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.CustomerGroups.AnyAsync())
        {
            db.CustomerGroups.AddRange(
                new CustomerGroup { CustomerGrpCode = "KH-DN", CustomerGrpName = "Khách hàng Doanh nghiệp", FlagActive = true },
                new CustomerGroup { CustomerGrpCode = "KH-DL", CustomerGrpName = "Đại lý / Nhà phân phối", FlagActive = true },
                new CustomerGroup { CustomerGrpCode = "KH-CN", CustomerGrpName = "Khách hàng Cá nhân", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.CustomerTypeMasters.AnyAsync())
        {
            db.CustomerTypeMasters.AddRange(
                new CustomerTypeMaster { CustomerType = "DN", CustomerTypeName = "Doanh nghiệp", FlagActive = true },
                new CustomerTypeMaster { CustomerType = "DL", CustomerTypeName = "Đại lý", FlagActive = true },
                new CustomerTypeMaster { CustomerType = "CN", CustomerTypeName = "Cá nhân", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.CustomerSources.AnyAsync())
        {
            db.CustomerSources.AddRange(
                new CustomerSource { CustomerSourceCode = "WEB", CustomerSourceName = "Website / Portal", FlagActive = true },
                new CustomerSource { CustomerSourceCode = "GT", CustomerSourceName = "Đối tác giới thiệu", FlagActive = true },
                new CustomerSource { CustomerSourceCode = "TRUCTIEP", CustomerSourceName = "Kinh doanh trực tiếp", FlagActive = true });
            await db.SaveChangesAsync();
        }

        if (!await db.Customers.AnyAsync())
        {
            db.Customers.AddRange(
                new Customer
                {
                    NetworkID = "NET01",
                    CustomerCodeSys = "SYS-KH-0001",
                    CustomerCode = "KH-MINHANH",
                    CustomerType = "DL",
                    CustomerTypeName = "Đại lý",
                    CustomerGrpCode = "KH-DL",
                    CustomerGrpName = "Đại lý / Nhà phân phối",
                    CustomerSourceCode = "TRUCTIEP",
                    CustomerSourceName = "Kinh doanh trực tiếp",
                    CustomerName = "Công ty TNHH Đại lý Minh Anh",
                    CustomerMobilePhone = "0903112233",
                    CustomerPhoneNo = "02437778899",
                    CustomerAddress = "Số 45 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                    CustomerEmail = "minhanh@dl.vn",
                    ContactName = "Nguyễn Minh Anh",
                    ContactPhone = "0903112233",
                    ContactEmail = "minhanh@dl.vn",
                    TaxCode = "0300445566",
                    MST = "0300445566",
                    RepresentName = "Nguyễn Minh Anh",
                    RepresentPosition = "Giám đốc",
                    BankCode = "VCB",
                    BankName = "Vietcombank",
                    BankAccountNo = "0011004455667",
                    ProvinceCode = "01",
                    ProvinceName = "Thành phố Hà Nội",
                    InvoiceCustomerName = "Nguyễn Minh Anh",
                    InvoiceOrgName = "Công ty TNHH Đại lý Minh Anh",
                    InvoiceCustomerAddress = "Số 45 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                    InvoiceEmailSend = "ketoan@minhanh.vn",
                    FlagDealer = true,
                    FlagActive = true,
                    CreateBy = "seed"
                },
                new Customer
                {
                    NetworkID = "NET01",
                    CustomerCodeSys = "SYS-KH-0002",
                    CustomerCode = "KH-PHUONGNAM",
                    CustomerType = "DL",
                    CustomerTypeName = "Đại lý",
                    CustomerGrpCode = "KH-DL",
                    CustomerGrpName = "Đại lý / Nhà phân phối",
                    CustomerSourceCode = "GT",
                    CustomerSourceName = "Đối tác giới thiệu",
                    CustomerName = "Công ty CP Đại lý Phương Nam",
                    CustomerMobilePhone = "0907778899",
                    CustomerAddress = "120 Cách Mạng Tháng 8, Quận 3, TP.HCM",
                    CustomerEmail = "pn@dl.vn",
                    ContactName = "Lê Phương Nam",
                    ContactPhone = "0907778899",
                    ContactEmail = "pn@dl.vn",
                    TaxCode = "0300778899",
                    MST = "0300778899",
                    RepresentName = "Lê Phương Nam",
                    RepresentPosition = "Chủ tịch HĐQT",
                    BankCode = "ACB",
                    BankName = "ACB",
                    BankAccountNo = "8899007788",
                    ProvinceCode = "79",
                    ProvinceName = "Thành phố Hồ Chí Minh",
                    FlagDealer = true,
                    FlagEndUser = true,
                    FlagActive = true,
                    CreateBy = "seed"
                },
                new Customer
                {
                    NetworkID = "NET01",
                    CustomerCodeSys = "SYS-KH-0003",
                    CustomerCode = "KH-ABC",
                    CustomerType = "DN",
                    CustomerTypeName = "Doanh nghiệp",
                    CustomerGrpCode = "KH-DN",
                    CustomerGrpName = "Khách hàng Doanh nghiệp",
                    CustomerSourceCode = "WEB",
                    CustomerSourceName = "Website / Portal",
                    CustomerName = "Công ty TNHH Giải pháp ABC",
                    CustomerMobilePhone = "0909988776",
                    CustomerAddress = "Lô A2, Khu CN Cao Hòa Lạc, Hà Nội",
                    CustomerEmail = "abc@sol.vn",
                    ContactName = "Phạm Tuấn Anh",
                    ContactPhone = "0909988776",
                    ContactEmail = "abc@sol.vn",
                    TaxCode = "0109988776",
                    MST = "0109988776",
                    RepresentName = "Phạm Tuấn Anh",
                    RepresentPosition = "Giám đốc kỹ thuật",
                    FlagSupplier = true,
                    FlagEndUser = true,
                    FlagActive = true,
                    CreateBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUsers.AnyAsync() && SeedPassword(production, "Admin@123") is { } adminPassword && SeedPassword(production, "User@123") is { } userPassword)
        {
            db.SysUsers.AddRange(
                new SysUser
                {
                    NetworkID = "NET01",
                    UserCode = "admin@vinacore.vn",
                    UserName = "Quản trị hệ thống HTC",
                    UserPasswordHash = ContractActorAuth.HashPassword(adminPassword),
                    EMail = "admin@vinacore.vn",
                    PhoneNo = "0901000001",
                    MST = "0100112233",
                    OrganCode = "0100112233",
                    DepartmentCode = "IT",
                    DepartmentName = "Phòng Công nghệ thông tin",
                    Position = "Giám đốc CNTT",
                    UserType = "Admin",
                    FlagSysAdmin = true,
                    FlagNNTAdmin = true,
                    FlagViewOrgCreate = true,
                    FlagViewOtherOrgCreate = true,
                    FlagActive = true,
                    ACLanguage = "vi",
                    ACTimeZone = "7",
                    CreateBy = "seed"
                },
                new SysUser
                {
                    NetworkID = "NET01",
                    UserCode = "phapche@vinacore.vn",
                    UserName = "Trần Minh Pháp",
                    UserPasswordHash = ContractActorAuth.HashPassword(userPassword),
                    EMail = "phapche@vinacore.vn",
                    PhoneNo = "0901000002",
                    MST = "0100112233",
                    OrganCode = "0100112233",
                    DepartmentCode = "PC",
                    DepartmentName = "Phòng Pháp chế",
                    Position = "Trưởng phòng Pháp chế",
                    UserType = "Manager",
                    FlagSysAdmin = false,
                    FlagNNTAdmin = true,
                    FlagViewOrgCreate = true,
                    FlagViewOtherOrgCreate = true,
                    FlagActive = true,
                    ACLanguage = "vi",
                    ACTimeZone = "7",
                    CreateBy = "seed"
                },
                new SysUser
                {
                    NetworkID = "NET01",
                    UserCode = "kinhdoanh@vinacore.vn",
                    UserName = "Phạm Văn Kinh",
                    UserPasswordHash = ContractActorAuth.HashPassword(userPassword),
                    EMail = "kinhdoanh@vinacore.vn",
                    PhoneNo = "0901000003",
                    MST = "0100112233-001",
                    OrganCode = "0100112233-001",
                    DepartmentCode = "KD",
                    DepartmentName = "Phòng Kinh doanh",
                    Position = "Chuyên viên Hợp đồng",
                    UserType = "User",
                    FlagSysAdmin = false,
                    FlagNNTAdmin = false,
                    FlagViewOrgCreate = true,
                    FlagViewOtherOrgCreate = false,
                    FlagActive = true,
                    ACLanguage = "vi",
                    ACTimeZone = "7",
                    CreateBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        var globalAdmins = new (string Email, string FullName, string Phone)[]
        {
            ("kientlt59@mmail.com", "Kien Admin", "0901000011"),
            ("kientlt59@gmail.com", "Kien Admin", "0901000014"),
            ("tltkien1705@gmail.com", "Kien TLT Admin", "0901000012"),
            ("vun75584@gmail.com", "Vu Admin", "0901000013")
        };
        foreach (var (email, fullName, phone) in globalAdmins)
        {
            var existingUser = await db.SysUsers.FirstOrDefaultAsync(
                u => u.UserCode.ToLower() == email || (u.EMail != null && u.EMail.ToLower() == email));
            if (existingUser is null && SeedPassword(production, "Admin@123") is { } password)
            {
                db.SysUsers.Add(new SysUser
                {
                    NetworkID = "NET01",
                    UserCode = email,
                    UserName = fullName,
                    UserPasswordHash = ContractActorAuth.HashPassword(password),
                    EMail = email,
                    PhoneNo = phone,
                    MST = "0100112233",
                    OrganCode = "0100112233",
                    DepartmentCode = "IT",
                    DepartmentName = "Phòng Công nghệ thông tin",
                    Position = "Quản trị hệ thống",
                    UserType = "Admin",
                    FlagSysAdmin = true,
                    FlagNNTAdmin = true,
                    FlagViewOrgCreate = true,
                    FlagViewOtherOrgCreate = true,
                    FlagActive = true,
                    ACLanguage = "vi",
                    ACTimeZone = "7",
                    CreateBy = "seed"
                });
            }
            // Không ghi đè mật khẩu admin đã tồn tại mỗi lần khởi động lại hệ thống.
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedWave5Async(AppDbContext db)
    {
        if (!await db.TempContracts.AnyAsync())
        {
            var t1 = new TempContract
            {
                TContractCode = "MHD-MB-001",
                NetworkID = "NET01",
                OrgCode = "0100112233",
                ContractType = "MB",
                TypeId = await db.ContractTypes.Where(x => x.Code == "MB").Select(x => (int?)x.Id).FirstOrDefaultAsync(),
                TContracName = "Mẫu Hợp đồng mua bán hàng hóa chuẩn",
                ContractName = "Hợp đồng mua bán hàng hóa, thiết bị",
                TContractBody = "Điều 1. Đối tượng hợp đồng: Bên A đồng ý bán và Bên B đồng ý mua hàng hóa theo bảng kê đính kèm.\nĐiều 2. Thanh toán & giao nhận theo thỏa thuận hai bên.",
                TContractFileName = "Mau-Hop-Dong-Mua-Ban.pdf",
                TContractFilePath = "/templates/Mau-Hop-Dong-Mua-Ban.pdf",
                TContractFileVersion = "1.0",
                FlagIsFilePath = true,
                FlagCreatePartnerSignFirst = false,
                FlagCheckOrderSign = true,
                FlagSysGenAccessKey = true,
                Remark = "Mẫu hợp đồng mua bán áp dụng cho khách hàng doanh nghiệp",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-10)
            };
            t1.Parties.AddRange([
                new TempContractParty { TContractCode = t1.TContractCode, PartyCode = "PARTY_A", CustomerCode = "HTC", CustomerName = "Công ty Cổ phần Giải pháp HTC", MST = "0100112233", CustomerAddress = "Số 18 Tam Trinh, Hai Bà Trưng, Hà Nội", CustomerEmail = "htc@corp.vn", CustomerPhoneNo = "0901000001", RepresentName = "Nguyễn Hoàng Minh", RepresentPosition = "Tổng Giám đốc", Description = "Bên bán" },
                new TempContractParty { TContractCode = t1.TContractCode, PartyCode = "PARTY_B1", CustomerCode = "KH-ABC", CustomerName = "Công ty TNHH Giải pháp ABC", MST = "0109988776", CustomerAddress = "Lô A2, Khu CN Cao Hòa Lạc, Hà Nội", CustomerEmail = "abc@sol.vn", CustomerPhoneNo = "0909988776", RepresentName = "Phạm Tuấn Anh", RepresentPosition = "Giám đốc kỹ thuật", Description = "Bên mua" }
            ]);
            t1.Users.AddRange([
                new TempContractUser { TContractCode = t1.TContractCode, PartyCode = "PARTY_A", Idx = 1, UserCodeSign = "admin@vinacore.vn", UserNameSign = "Nguyễn Hoàng Minh", UserEmail = "htc@corp.vn", UserPhone = "0901000001" },
                new TempContractUser { TContractCode = t1.TContractCode, PartyCode = "PARTY_B1", Idx = 2, UserCodeSign = "abc@sol.vn", UserNameSign = "Phạm Tuấn Anh", UserEmail = "abc@sol.vn", UserPhone = "0909988776" }
            ]);
            t1.Elements.AddRange([
                new TempContractElement { TContractCode = t1.TContractCode, ElementId = "TPL-EL-1", SignByCode = "PARTY_A", ElementType = "DIGITAL", ElementCode = "SIGN_A", ElementName = "Chữ ký số Bên A", PageIdx = 1, ElementX = 60, ElementY = 640, ElementWidth = 180, ElementHeight = 60 },
                new TempContractElement { TContractCode = t1.TContractCode, ElementId = "TPL-EL-2", SignByCode = "PARTY_B1", ElementType = "DIGITAL", ElementCode = "SIGN_B", ElementName = "Chữ ký số Bên B", PageIdx = 1, ElementX = 320, ElementY = 640, ElementWidth = 180, ElementHeight = 60 },
                new TempContractElement { TContractCode = t1.TContractCode, ElementId = "TPL-EL-3", SignByCode = "PARTY_A", ElementType = "CONTRACTNO", ElementCode = "CONTRACTNO", ElementName = "Số hợp đồng", PageIdx = 1, ElementX = 200, ElementY = 90, ElementWidth = 160, ElementHeight = 28 }
            ]);
            t1.Files.Add(new TempContractFile { TContractCode = t1.TContractCode, Idx = 1, ContractFileName = "Phu-Luc-Quy-Cach.pdf", ContractFilePath = "/templates/Phu-Luc-Quy-Cach.pdf", ContractFileDesc = "Bảng quy cách tiêu chuẩn", RefDocType = "ANNEX", FlagPublic = true });

            var t2 = new TempContract
            {
                TContractCode = "MHD-DL-001",
                NetworkID = "NET01",
                OrgCode = "0100112233",
                ContractType = "DL",
                TypeId = await db.ContractTypes.Where(x => x.Code == "DL").Select(x => (int?)x.Id).FirstOrDefaultAsync(),
                TContracName = "Mẫu Hợp đồng đại lý phân phối",
                ContractName = "Hợp đồng nguyên tắc đại lý phân phối khu vực",
                TContractBody = "Điều 1. Phạm vi đại lý & chính sách chiết khấu.\nĐiều 2. Cam kết doanh số và bảo hành sản phẩm.",
                TContractFileName = "Mau-Hop-Dong-Dai-Ly.pdf",
                TContractFilePath = "/templates/Mau-Hop-Dong-Dai-Ly.pdf",
                TContractFileVersion = "1.0",
                FlagIsFilePath = true,
                FlagCreatePartnerSignFirst = true,
                FlagCheckOrderSign = false,
                FlagSysGenAccessKey = true,
                Remark = "Áp dụng cho hệ thống đại lý toàn quốc",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-7)
            };
            t2.Parties.Add(new TempContractParty { TContractCode = t2.TContractCode, PartyCode = "PARTY_A", CustomerCode = "HTC", CustomerName = "Công ty Cổ phần Giải pháp HTC", MST = "0100112233", CustomerEmail = "htc@corp.vn", RepresentName = "Nguyễn Hoàng Minh", RepresentPosition = "Tổng Giám đốc" });
            t2.Users.Add(new TempContractUser { TContractCode = t2.TContractCode, PartyCode = "PARTY_A", Idx = 1, UserCodeSign = "admin@vinacore.vn", UserNameSign = "Nguyễn Hoàng Minh", UserEmail = "htc@corp.vn" });

            var t3 = new TempContract
            {
                TContractCode = "MHD-DV-001",
                NetworkID = "NET01",
                OrgCode = "0100112233-001",
                ContractType = "DV",
                TypeId = await db.ContractTypes.Where(x => x.Code == "DV").Select(x => (int?)x.Id).FirstOrDefaultAsync(),
                TContracName = "Mẫu Hợp đồng dịch vụ phần mềm (Tạm dừng)",
                ContractName = "Hợp đồng cung cấp dịch vụ triển khai phần mềm",
                TContractBody = "Điều 1. Phạm vi dịch vụ & SLA hỗ trợ kỹ thuật.",
                FlagActive = false,
                Remark = "Phiên bản cũ đã ngừng sử dụng",
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-20)
            };

            db.TempContracts.AddRange(t1, t2, t3);
            await db.SaveChangesAsync();
        }

        if (!await db.ProductBoms.AnyAsync())
        {
            var combo = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == "PRD-2026-0003");
            var token = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == "PRD-2026-0001");
            var pkg = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == "PRD-2026-0002");
            if (combo != null && token != null && pkg != null)
            {
                db.ProductBoms.AddRange(
                    new ProductBom
                    {
                        ParentProductId = combo.Id,
                        ProductCodeParent = combo.ProductCode,
                        ComponentProductId = token.Id,
                        ProductCode = token.ProductCode,
                        ProductCodeUser = token.ProductCodeUser,
                        ProductName = token.ProductName,
                        UnitCode = token.UnitCode,
                        Qty = 1m,
                        UPBuy = token.UPBuy,
                        UPSell = token.UPSell,
                        FlagActive = true,
                        CreateBy = "seed"
                    },
                    new ProductBom
                    {
                        ParentProductId = combo.Id,
                        ProductCodeParent = combo.ProductCode,
                        ComponentProductId = pkg.Id,
                        ProductCode = pkg.ProductCode,
                        ProductCodeUser = pkg.ProductCodeUser,
                        ProductName = pkg.ProductName,
                        UnitCode = pkg.UnitCode,
                        Qty = 1m,
                        UPBuy = pkg.UPBuy,
                        UPSell = pkg.UPSell,
                        FlagActive = true,
                        CreateBy = "seed"
                    }
                );
                await db.SaveChangesAsync();
            }
        }
    }

    /// <summary>Idempotent SQLite schema upgrade (tránh bẫy #28: EnsureCreated bỏ qua DB đã tồn tại).</summary>
    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

        var createTables = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "ContractFiles" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractFiles" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "Idx" INTEGER NOT NULL DEFAULT 0,
                "ContractFileName" TEXT NOT NULL DEFAULT '',
                "ContractFilePath" TEXT NULL,
                "ContractFileDesc" TEXT NULL,
                "RefDocType" TEXT NULL,
                "FlagPublic" INTEGER NOT NULL DEFAULT 1,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "CreatedAt" TEXT NOT NULL DEFAULT ''
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractElements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractElements" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "PartyId" INTEGER NULL,
                "ElementId" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NULL,
                "ElementType" TEXT NOT NULL DEFAULT 'DIGITAL',
                "ElementCode" TEXT NULL,
                "ElementName" TEXT NULL,
                "ElementDes" TEXT NULL,
                "PageIdx" INTEGER NOT NULL DEFAULT 1,
                "ElementX" TEXT NOT NULL DEFAULT '0',
                "ElementY" TEXT NOT NULL DEFAULT '0',
                "ElementWidth" TEXT NOT NULL DEFAULT '180',
                "ElementHeight" TEXT NOT NULL DEFAULT '60',
                "ElementTypeValue" TEXT NULL,
                "ElementSignStatus" TEXT NOT NULL DEFAULT 'PENDING',
                "TimeOfSigning" TEXT NULL,
                "ConfirmBy" TEXT NULL,
                "SignTypeCTS" TEXT NULL,
                "SerialNumberCA" TEXT NULL,
                "SigningReason" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractAttributes" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractAttributes" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "AttributeContractCode" TEXT NOT NULL DEFAULT '',
                "AttributeName" TEXT NOT NULL DEFAULT '',
                "DefaultValues" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractCheckers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractCheckers" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "UserCode" TEXT NOT NULL DEFAULT '',
                "Idx" INTEGER NOT NULL DEFAULT 1,
                "UserName" TEXT NOT NULL DEFAULT '',
                "Email" TEXT NULL,
                "Position" TEXT NULL,
                "FlagChecker" INTEGER NOT NULL DEFAULT 1,
                "FlagCheck" INTEGER NOT NULL DEFAULT 0,
                "FlagSeq" INTEGER NOT NULL DEFAULT 1,
                "Remark" TEXT NULL,
                "ACAvatar" TEXT NULL,
                "CheckDTimeUTC" TEXT NULL,
                "ApprovedDTimeUTC" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractUserAccesses" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractUserAccesses" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "UserCode" TEXT NOT NULL DEFAULT '',
                "UserName" TEXT NOT NULL DEFAULT '',
                "EMail" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT ''
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractSendHists" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractSendHists" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NULL,
                "UserToken" TEXT NULL,
                "UserName" TEXT NULL,
                "DTimeSend" TEXT NOT NULL DEFAULT '',
                "ChannelType" TEXT NOT NULL DEFAULT 'EMAIL',
                "BulletinType" TEXT NOT NULL DEFAULT 'CONTRACT',
                "InfoReceive" TEXT NOT NULL DEFAULT '',
                "PartyName" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "Remark" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "FinishedContractReasons" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_FinishedContractReasons" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractFinishReasonCode" TEXT NOT NULL DEFAULT '',
                "ContractFinishReasonName" TEXT NOT NULL DEFAULT '',
                "FinishType" TEXT NULL,
                "FinishDescription" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductTypeMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductTypeMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductType" TEXT NOT NULL DEFAULT 'PRODUCT',
                "ProductTypeName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductGroups" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductGroups" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductGrpCode" TEXT NOT NULL DEFAULT '',
                "ProductGrpCodeParent" TEXT NULL,
                "ProductGrpName" TEXT NOT NULL DEFAULT '',
                "ProductGrpDesc" TEXT NULL,
                "BrandCode" TEXT NULL,
                "ProductGrpLevel" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductBrands" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductBrands" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "BrandCode" TEXT NOT NULL DEFAULT '',
                "BrandName" TEXT NOT NULL DEFAULT '',
                "Remark" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "VatRates" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_VatRates" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "VATRateCode" TEXT NOT NULL DEFAULT '',
                "VATRate" TEXT NOT NULL DEFAULT '0',
                "VATDesc" TEXT NOT NULL DEFAULT '',
                "Remark" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductAttributes" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductAttributes" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "AttributeCode" TEXT NOT NULL DEFAULT '',
                "AttributeName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductDynamicFields" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductDynamicFields" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "Code" TEXT NOT NULL DEFAULT '',
                "Title" TEXT NOT NULL DEFAULT '',
                "ControlType" INTEGER NOT NULL DEFAULT 1,
                "DataType" INTEGER NOT NULL DEFAULT 1,
                "DefaultValue" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "Products" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Products" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "NetworkID" TEXT NULL,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "ProductLevelSys" TEXT NOT NULL DEFAULT 'ROOTPRD',
                "ProductCodeUser" TEXT NOT NULL DEFAULT '',
                "BrandCode" TEXT NULL,
                "BrandName" TEXT NULL,
                "ProductType" TEXT NOT NULL DEFAULT 'PRODUCT',
                "ProductTypeName" TEXT NULL,
                "ProductGrpCode" TEXT NOT NULL DEFAULT '',
                "ProductGrpName" TEXT NULL,
                "ProductName" TEXT NOT NULL DEFAULT '',
                "ProductNameEN" TEXT NULL,
                "ProductBarCode" TEXT NULL,
                "ProductCodeNetwork" TEXT NULL,
                "ProductCodeBase" TEXT NULL,
                "ProductCodeRoot" TEXT NULL,
                "ProductDelType" TEXT NULL,
                "FlagSerial" INTEGER NOT NULL DEFAULT 0,
                "FlagLot" INTEGER NOT NULL DEFAULT 0,
                "FlagFG" INTEGER NOT NULL DEFAULT 0,
                "ValConvert" TEXT NOT NULL DEFAULT '1',
                "VATRateCode" TEXT NULL,
                "VATRate" TEXT NOT NULL DEFAULT '0',
                "UnitCode" TEXT NULL,
                "FlagSell" INTEGER NOT NULL DEFAULT 1,
                "FlagBuy" INTEGER NOT NULL DEFAULT 1,
                "UPBuy" TEXT NOT NULL DEFAULT '0',
                "UPSell" TEXT NOT NULL DEFAULT '0',
                "QtyMaxSt" TEXT NOT NULL DEFAULT '0',
                "QtyMinSt" TEXT NOT NULL DEFAULT '0',
                "QtyEffSt" TEXT NOT NULL DEFAULT '0',
                "ListOfPrdDynamicFieldValue" TEXT NULL,
                "ProductStd" TEXT NULL,
                "ProductExpiry" TEXT NULL,
                "ProductQuyCach" TEXT NULL,
                "ProductMnfUrl" TEXT NULL,
                "ProductIntro" TEXT NULL,
                "ProductUserGuide" TEXT NULL,
                "ProductDrawing" TEXT NULL,
                "ProductOrigin" TEXT NULL,
                "CustomField1" TEXT NULL,
                "CustomField2" TEXT NULL,
                "CustomField3" TEXT NULL,
                "CustomField4" TEXT NULL,
                "CustomField5" TEXT NULL,
                "Remark" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "SolutionCode" TEXT NULL,
                "CodeGuid" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductImages" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductImages" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "Idx" INTEGER NOT NULL DEFAULT 0,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "ProductImagePath" TEXT NOT NULL DEFAULT '',
                "ProductImageSpec" TEXT NULL,
                "FlagIsImagePath" INTEGER NOT NULL DEFAULT 1,
                "ProductImageName" TEXT NULL,
                "ProductImageDesc" TEXT NULL,
                "FlagPrimaryImage" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductFiles" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductFiles" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "Idx" INTEGER NOT NULL DEFAULT 0,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "ProductFileSpec" TEXT NULL,
                "ProductFilePath" TEXT NOT NULL DEFAULT '',
                "FlagIsFilePath" INTEGER NOT NULL DEFAULT 1,
                "ProductFileName" TEXT NOT NULL DEFAULT '',
                "ProductFileDesc" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductAttributeValues" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductAttributeValues" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "AttributeCode" TEXT NOT NULL DEFAULT '',
                "AttributeName" TEXT NULL,
                "AttributeValue" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "OrgBranches" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_OrgBranches" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "OrgCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "MST" TEXT NOT NULL DEFAULT '',
                "MSTParent" TEXT NULL,
                "NNTFullName" TEXT NOT NULL DEFAULT '',
                "NNTShortName" TEXT NULL,
                "NNTAddress" TEXT NOT NULL DEFAULT '',
                "NNTPhone" TEXT NULL,
                "NNTMobile" TEXT NULL,
                "NNTFax" TEXT NULL,
                "ProvinceCode" TEXT NULL,
                "ProvinceName" TEXT NULL,
                "DistrictCode" TEXT NULL,
                "DistrictName" TEXT NULL,
                "AreaCode" TEXT NULL,
                "AreaName" TEXT NULL,
                "DLCode" TEXT NULL,
                "BizType" TEXT NULL,
                "BizFieldCode" TEXT NULL,
                "BizSizeCode" TEXT NULL,
                "PresentBy" TEXT NOT NULL DEFAULT '',
                "NNTPosition" TEXT NULL,
                "PresentIDNo" TEXT NULL,
                "PresentIDType" TEXT NULL,
                "GovTaxID" TEXT NULL,
                "ContactName" TEXT NOT NULL DEFAULT '',
                "ContactPhone" TEXT NULL,
                "ContactEmail" TEXT NOT NULL DEFAULT '',
                "Website" TEXT NULL,
                "AccNo" TEXT NULL,
                "AccHolder" TEXT NULL,
                "BankName" TEXT NULL,
                "SignType" TEXT NULL,
                "CANumber" TEXT NULL,
                "CAOrg" TEXT NULL,
                "CAEffDTimeUTCStart" TEXT NULL,
                "CAEffDTimeUTCEnd" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "Remark" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "OrgSignConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_OrgSignConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "OrgBranchId" INTEGER NOT NULL,
                "OrgCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "SignType" TEXT NOT NULL DEFAULT 'USBTOKEN',
                "CANumber" TEXT NULL,
                "CAOrg" TEXT NULL,
                "CAEffDTimeUTCStart" TEXT NULL,
                "CAEffDTimeUTCEnd" TEXT NULL,
                "CTSPath" TEXT NULL,
                "CTSPwd" TEXT NULL,
                "ServerSignFilePath" TEXT NULL,
                "ServerSignPassword" TEXT NULL,
                "SupplierCode" TEXT NULL,
                "RemoteSignAgreementUUID" TEXT NULL,
                "RemoteSignPassCode" TEXT NULL,
                "AuthenCode" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "UpdateBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "CustomerGroups" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerGroups" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "CustomerGrpCode" TEXT NOT NULL DEFAULT '',
                "CustomerGrpName" TEXT NOT NULL DEFAULT '',
                "CustomerGrpDesc" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "CustomerTypeMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerTypeMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "CustomerType" TEXT NOT NULL DEFAULT '',
                "CustomerTypeName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "CustomerSources" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerSources" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "CustomerSourceCode" TEXT NOT NULL DEFAULT '',
                "CustomerSourceName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "Customers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Customers" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "NetworkID" TEXT NULL,
                "CustomerCodeSys" TEXT NOT NULL DEFAULT '',
                "CustomerCode" TEXT NOT NULL DEFAULT '',
                "CustomerType" TEXT NULL,
                "CustomerTypeName" TEXT NULL,
                "CustomerGrpCode" TEXT NULL,
                "CustomerGrpName" TEXT NULL,
                "CustomerSourceCode" TEXT NULL,
                "CustomerSourceName" TEXT NULL,
                "CustomerName" TEXT NOT NULL DEFAULT '',
                "CustomerNameEN" TEXT NULL,
                "CustomerGender" TEXT NULL,
                "CustomerPhoneNo" TEXT NULL,
                "CustomerMobilePhone" TEXT NULL,
                "CustomerAddress" TEXT NULL,
                "CustomerEmail" TEXT NULL,
                "CustomerDateOfBirth" TEXT NULL,
                "ProvinceCode" TEXT NULL,
                "ProvinceName" TEXT NULL,
                "DistrictCode" TEXT NULL,
                "DistrictName" TEXT NULL,
                "WardCode" TEXT NULL,
                "WardName" TEXT NULL,
                "AreaCode" TEXT NULL,
                "AreaName" TEXT NULL,
                "GovIDType" TEXT NULL,
                "GovIDCardNo" TEXT NULL,
                "TaxCode" TEXT NULL,
                "MST" TEXT NULL,
                "BankCode" TEXT NULL,
                "BankName" TEXT NULL,
                "BankAccountNo" TEXT NULL,
                "RepresentName" TEXT NULL,
                "RepresentPosition" TEXT NULL,
                "UserCodeOwner" TEXT NULL,
                "ContactName" TEXT NULL,
                "ContactPhone" TEXT NULL,
                "ContactEmail" TEXT NULL,
                "Fax" TEXT NULL,
                "Facebook" TEXT NULL,
                "InvoiceCustomerName" TEXT NULL,
                "InvoiceCustomerAddress" TEXT NULL,
                "InvoiceOrgName" TEXT NULL,
                "InvoiceEmailSend" TEXT NULL,
                "FlagDealer" INTEGER NOT NULL DEFAULT 0,
                "FlagSupplier" INTEGER NOT NULL DEFAULT 0,
                "FlagEndUser" INTEGER NOT NULL DEFAULT 0,
                "FlagShipper" INTEGER NOT NULL DEFAULT 0,
                "FlagBank" INTEGER NOT NULL DEFAULT 0,
                "FlagInsurrance" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "Remark" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "SysUsers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysUsers" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "NetworkID" TEXT NULL,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "UserName" TEXT NOT NULL DEFAULT '',
                "UserPasswordHash" TEXT NOT NULL DEFAULT '',
                "PhoneNo" TEXT NULL,
                "EMail" TEXT NULL,
                "MST" TEXT NULL,
                "OrganCode" TEXT NULL,
                "DepartmentCode" TEXT NULL,
                "DepartmentName" TEXT NULL,
                "Position" TEXT NULL,
                "UserType" TEXT NOT NULL DEFAULT 'User',
                "Avatar" TEXT NULL,
                "UUID" TEXT NULL,
                "FlagDLAdmin" INTEGER NOT NULL DEFAULT 0,
                "FlagSysAdmin" INTEGER NOT NULL DEFAULT 0,
                "FlagNNTAdmin" INTEGER NOT NULL DEFAULT 0,
                "FlagViewOrgCreate" INTEGER NOT NULL DEFAULT 1,
                "FlagViewOtherOrgCreate" INTEGER NOT NULL DEFAULT 1,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "ACId" TEXT NULL,
                "ACLanguage" TEXT NULL,
                "ACTimeZone" TEXT NULL,
                "Remark" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OrgBranches_OrgId_MST\" ON \"OrgBranches\" (\"OrgId\", \"MST\");",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Customers_OrgId_CustomerCode\" ON \"Customers\" (\"OrgId\", \"CustomerCode\");",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUsers_OrgId_UserCode\" ON \"SysUsers\" (\"OrgId\", \"UserCode\");",
            """
            CREATE TABLE IF NOT EXISTS "TempContracts" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TempContracts" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TContractCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "OrgCode" TEXT NULL,
                "ContractType" TEXT NULL,
                "TypeId" INTEGER NULL,
                "TContracName" TEXT NOT NULL DEFAULT '',
                "ContractName" TEXT NULL,
                "TContractBody" TEXT NULL,
                "TContractFileName" TEXT NULL,
                "TContractFilePath" TEXT NULL,
                "TContractFileVersion" TEXT NULL,
                "FlagIsFilePath" INTEGER NOT NULL DEFAULT 1,
                "FlagCreatePartnerSignFirst" INTEGER NOT NULL DEFAULT 0,
                "FlagCheckOrderSign" INTEGER NOT NULL DEFAULT 0,
                "FlagSysGenAccessKey" INTEGER NOT NULL DEFAULT 0,
                "Remark" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "TempContractParties" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TempContractParties" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TempContractId" INTEGER NOT NULL,
                "TContractCode" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NOT NULL DEFAULT 'PARTY_A',
                "CustomerCodeSys" TEXT NULL,
                "CustomerCode" TEXT NULL,
                "CustomerName" TEXT NULL,
                "MST" TEXT NULL,
                "CustomerAddress" TEXT NULL,
                "CustomerEmail" TEXT NULL,
                "CustomerPhoneNo" TEXT NULL,
                "CustomerWebsite" TEXT NULL,
                "BankAccountNo" TEXT NULL,
                "BankCode" TEXT NULL,
                "BankName" TEXT NULL,
                "RepresentName" TEXT NULL,
                "RepresentPosition" TEXT NULL,
                "Description" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "TempContractUsers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TempContractUsers" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TempContractId" INTEGER NOT NULL,
                "TContractCode" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NOT NULL DEFAULT 'PARTY_A',
                "Idx" INTEGER NOT NULL DEFAULT 1,
                "UserCodeSysSign" TEXT NULL,
                "UserCodeSign" TEXT NULL,
                "UserNameSign" TEXT NOT NULL DEFAULT '',
                "UserEmail" TEXT NULL,
                "UserPhone" TEXT NULL,
                "UserZalo" TEXT NULL,
                "AccessKey" TEXT NULL,
                "SignDetailJson" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "TempContractElements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TempContractElements" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TempContractId" INTEGER NOT NULL,
                "TContractCode" TEXT NOT NULL DEFAULT '',
                "ElementId" TEXT NOT NULL DEFAULT '',
                "SignByCode" TEXT NULL,
                "DataType" TEXT NULL,
                "ElementType" TEXT NOT NULL DEFAULT 'DIGITAL',
                "ParamContractCode" TEXT NULL,
                "ElementCode" TEXT NULL,
                "ElementName" TEXT NULL,
                "ElementDes" TEXT NULL,
                "ElementTypeValue" TEXT NULL,
                "PageIdx" INTEGER NOT NULL DEFAULT 1,
                "ElementX" TEXT NOT NULL DEFAULT '0',
                "ElementY" TEXT NOT NULL DEFAULT '0',
                "ElementWidth" TEXT NOT NULL DEFAULT '180',
                "ElementHeight" TEXT NOT NULL DEFAULT '60',
                "PageWidth" TEXT NOT NULL DEFAULT '595',
                "PageHeight" TEXT NOT NULL DEFAULT '842',
                "ElementImageName" TEXT NULL,
                "FlagIsFilePath" TEXT NULL,
                "SignTypeCTS" TEXT NULL,
                "ElementJson" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "TempContractFiles" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TempContractFiles" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TempContractId" INTEGER NOT NULL,
                "TContractCode" TEXT NOT NULL DEFAULT '',
                "Idx" INTEGER NOT NULL DEFAULT 0,
                "ContractFileName" TEXT NOT NULL DEFAULT '',
                "ContractFilePath" TEXT NULL,
                "ContractFileDesc" TEXT NULL,
                "RefDocType" TEXT NULL,
                "FlagPublic" INTEGER NOT NULL DEFAULT 1,
                "FlagActive" INTEGER NOT NULL DEFAULT 1
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProductBoms" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductBoms" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ParentProductId" INTEGER NOT NULL,
                "ProductCodeParent" TEXT NOT NULL DEFAULT '',
                "ComponentProductId" INTEGER NOT NULL,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "ProductCodeUser" TEXT NULL,
                "ProductName" TEXT NULL,
                "UnitCode" TEXT NULL,
                "Qty" TEXT NOT NULL DEFAULT '1',
                "UPBuy" TEXT NOT NULL DEFAULT '0',
                "UPSell" TEXT NOT NULL DEFAULT '0',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT '',
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_TempContracts_OrgId_TContractCode\" ON \"TempContracts\" (\"OrgId\", \"TContractCode\");",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProductBoms_OrgId_ParentProductId_ProductCode\" ON \"ProductBoms\" (\"OrgId\", \"ParentProductId\", \"ProductCode\");",
            """
            CREATE TABLE IF NOT EXISTS "ParamContractElements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ParamContractElements" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ParamContractCode" TEXT NOT NULL DEFAULT '',
                "ParamContractName" TEXT NOT NULL DEFAULT '',
                "ParamContractType" TEXT NULL,
                "ParamContractDes" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ParamContractElements_OrgId_ParamContractCode\" ON \"ParamContractElements\" (\"OrgId\", \"ParamContractCode\");",
            """
            CREATE TABLE IF NOT EXISTS "ContractBatchResults" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractBatchResults" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "BatchGuid" TEXT NOT NULL DEFAULT '',
                "ActionType" TEXT NOT NULL DEFAULT 'SAVEDRAFT',
                "ContractId" INTEGER NULL,
                "ContractCode" TEXT NULL,
                "ContractNo" TEXT NULL,
                "ApprDTimeUTC" TEXT NULL,
                "CustomerCode" TEXT NULL,
                "CustomerMST" TEXT NULL,
                "CustomerName" TEXT NULL,
                "CustomerEmail" TEXT NULL,
                "CustomerPhoneNo" TEXT NULL,
                "PartyCode" TEXT NULL,
                "UserNameSign" TEXT NULL,
                "UserEmail" TEXT NULL,
                "UserPhone" TEXT NULL,
                "UserToken" TEXT NULL,
                "ChannelType" TEXT NULL,
                "Message" TEXT NOT NULL DEFAULT 'OK',
                "Detail" TEXT NULL,
                "FlagResult" TEXT NOT NULL DEFAULT '1',
                "CreatedAt" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE INDEX IF NOT EXISTS \"IX_ContractBatchResults_OrgId_BatchGuid\" ON \"ContractBatchResults\" (\"OrgId\", \"BatchGuid\");",
            """
            CREATE TABLE IF NOT EXISTS "ContractClauseTemplates" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractClauseTemplates" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ClauseCode" TEXT NOT NULL DEFAULT '',
                "Title" TEXT NOT NULL DEFAULT '',
                "Category" TEXT NOT NULL DEFAULT 'GENERAL',
                "VersionNo" INTEGER NOT NULL DEFAULT 1,
                "VersionTag" TEXT NOT NULL DEFAULT 'v1.0',
                "Body" TEXT NOT NULL DEFAULT '',
                "ChangeSummary" TEXT NULL,
                "IsCurrent" INTEGER NOT NULL DEFAULT 1,
                "EffectiveFrom" TEXT NOT NULL DEFAULT '',
                "Author" TEXT NOT NULL DEFAULT 'system',
                "CreatedAt" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractClauseTemplates_OrgId_ClauseCode_VersionNo\" ON \"ContractClauseTemplates\" (\"OrgId\", \"ClauseCode\", \"VersionNo\");",
            """
            CREATE TABLE IF NOT EXISTS "ContractBulkSignAudits" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractBulkSignAudits" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "BatchGuid" TEXT NOT NULL DEFAULT '',
                "SignMode" TEXT NOT NULL DEFAULT 'USBTOKEN',
                "TotalContracts" INTEGER NOT NULL DEFAULT 0,
                "SuccessCount" INTEGER NOT NULL DEFAULT 0,
                "FailedCount" INTEGER NOT NULL DEFAULT 0,
                "Actor" TEXT NOT NULL DEFAULT 'api',
                "CertSerial" TEXT NULL,
                "ContractCodesSummary" TEXT NULL,
                "ExecutedAtUtc" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE INDEX IF NOT EXISTS \"IX_ContractBulkSignAudits_OrgId_BatchGuid\" ON \"ContractBulkSignAudits\" (\"OrgId\", \"BatchGuid\");",
            """
            CREATE TABLE IF NOT EXISTS "ContractWorkflowAudits" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractWorkflowAudits" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractId" INTEGER NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "FromStage" TEXT NOT NULL DEFAULT 'Draft',
                "ToStage" TEXT NOT NULL DEFAULT 'LegalReview',
                "SigningMode" TEXT NOT NULL DEFAULT 'SEQUENTIAL',
                "Action" TEXT NOT NULL DEFAULT 'TRANSITION',
                "Actor" TEXT NOT NULL DEFAULT 'api',
                "Note" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE INDEX IF NOT EXISTS \"IX_ContractWorkflowAudits_OrgId_ContractId\" ON \"ContractWorkflowAudits\" (\"OrgId\", \"ContractId\");",
            """
            CREATE TABLE IF NOT EXISTS "EmailGatewayConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_EmailGatewayConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "Provider" TEXT NOT NULL DEFAULT 'BREVO',
                "ApiKey" TEXT NULL,
                "SenderEmail" TEXT NULL,
                "SenderName" TEXT NULL,
                "ReplyToEmail" TEXT NULL,
                "SmtpHost" TEXT NULL,
                "SmtpPort" INTEGER NULL,
                "SmtpUser" TEXT NULL,
                "SmtpPass" TEXT NULL,
                "UpdatedBy" TEXT NULL,
                "UpdatedAt" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE INDEX IF NOT EXISTS \"IX_EmailGatewayConfigs_OrgId\" ON \"EmailGatewayConfigs\" (\"OrgId\");",
            """
            CREATE TABLE IF NOT EXISTS "DocumentSignatureFields" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_DocumentSignatureFields" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "DocumentId" INTEGER NOT NULL,
                "RecipientId" INTEGER NULL,
                "FieldKey" TEXT NOT NULL DEFAULT '',
                "FieldType" TEXT NOT NULL DEFAULT 'Signature',
                "PageNo" INTEGER NOT NULL DEFAULT 1,
                "XRatio" REAL NOT NULL DEFAULT 0,
                "YRatio" REAL NOT NULL DEFAULT 0,
                "WidthRatio" REAL NOT NULL DEFAULT 0.3,
                "HeightRatio" REAL NOT NULL DEFAULT 0.08,
                "Required" INTEGER NOT NULL DEFAULT 1,
                "SignerRole" TEXT NOT NULL DEFAULT 'PARTY_A',
                "SignerName" TEXT NOT NULL DEFAULT '',
                "Label" TEXT NOT NULL DEFAULT '',
                "TextValue" TEXT NULL,
                "SignatureImageBase64" TEXT NULL,
                "CertSerial" TEXT NULL,
                "SignedAtUtc" TEXT NULL,
                "ExternalMiniSignEnvelopeId" TEXT NULL,
                "SyncedToMiniSignAtUtc" TEXT NULL,
                "UpdatedAtUtc" TEXT NOT NULL DEFAULT ''
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DocumentSignatureFields_OrgId_DocumentId_FieldKey\" ON \"DocumentSignatureFields\" (\"OrgId\", \"DocumentId\", \"FieldKey\");"
        };
        foreach (var ddl in createTables)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

        await EnsureSqliteColumnsAsync(conn, "ContractTypes", ContractTypeCols);
        await EnsureSqliteColumnsAsync(conn, "Contracts", ContractCols);
        await EnsureSqliteColumnsAsync(conn, "Parties", PartyCols);
        await EnsureSqliteColumnsAsync(conn, "ContractElements", ElementCols);
        await EnsureSqliteColumnsAsync(conn, "ContractSendHists", SendHistCols);
        await EnsureSqliteColumnsAsync(conn, "Signatures", SignatureCols);
        await EnsureSqliteColumnsAsync(conn, "Customers", CustomerCols);
        await EnsureSqliteColumnsAsync(conn, "ParamContractElements", ParamContractElementCols);
    }

    private static async Task EnsureSqliteColumnsAsync(
        System.Data.Common.DbConnection conn,
        string tableName,
        (string Name, string SqliteType, string PgType)[] cols)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = $"PRAGMA table_info(\"{tableName}\");";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                existing.Add(reader.GetString(1));
        }
        if (existing.Count == 0) return;

        foreach (var (name, sqliteType, _) in cols)
        {
            if (existing.Contains(name)) continue;
            await using var alter = conn.CreateCommand();
            alter.CommandText = $"ALTER TABLE \"{tableName}\" ADD COLUMN \"{name}\" {sqliteType};";
            await alter.ExecuteNonQueryAsync();
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var tables = new[]
        {
            "ContractTypes", "Contracts", "Parties", "Signatures", "ContractFiles", "ContractElements",
            "ContractAttributes", "ContractCheckers", "ContractUserAccesses", "ContractSendHists", "FinishedContractReasons",
            "ProductTypeMasters", "ProductGroups", "ProductBrands", "VatRates", "ProductAttributes", "ProductDynamicFields",
            "Products", "ProductImages", "ProductFiles", "ProductAttributeValues",
            "OrgBranches", "OrgSignConfigs", "CustomerGroups", "CustomerTypeMasters", "CustomerSources", "Customers", "SysUsers",
            "TempContracts", "TempContractParties", "TempContractUsers", "TempContractElements", "TempContractFiles", "ProductBoms",
            "ParamContractElements", "ContractBatchResults",
            "ContractClauseTemplates", "ContractBulkSignAudits", "ContractWorkflowAudits", "EmailGatewayConfigs", "DocumentSignatureFields"
        };
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minicontract.\"Orgs\" (\"ApiKey\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"Idx\" integer NOT NULL DEFAULT 0, \"ContractFileName\" text NOT NULL DEFAULT '', \"ContractFilePath\" text NULL, \"ContractFileDesc\" text NULL, \"RefDocType\" text NULL, \"FlagPublic\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractElements\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"PartyId\" integer NULL, \"ElementId\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"ElementType\" text NOT NULL DEFAULT 'DIGITAL', \"ElementCode\" text NULL, \"ElementName\" text NULL, \"ElementDes\" text NULL, \"PageIdx\" integer NOT NULL DEFAULT 1, \"ElementX\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementY\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementWidth\" numeric(10,2) NOT NULL DEFAULT 180, \"ElementHeight\" numeric(10,2) NOT NULL DEFAULT 60, \"ElementTypeValue\" text NULL, \"ElementSignStatus\" text NOT NULL DEFAULT 'PENDING', \"TimeOfSigning\" timestamp NULL, \"ConfirmBy\" text NULL, \"SignTypeCTS\" text NULL, \"SerialNumberCA\" text NULL, \"SigningReason\" text NULL)",
            // Wave 2 — Modal hợp đồng
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractAttributes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"AttributeContractCode\" text NOT NULL DEFAULT '', \"AttributeName\" text NOT NULL DEFAULT '', \"DefaultValues\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractCheckers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"Idx\" integer NOT NULL DEFAULT 1, \"UserName\" text NOT NULL DEFAULT '', \"Email\" text NULL, \"Position\" text NULL, \"FlagChecker\" boolean NOT NULL DEFAULT true, \"FlagCheck\" boolean NOT NULL DEFAULT false, \"FlagSeq\" boolean NOT NULL DEFAULT true, \"Remark\" text NULL, \"ACAvatar\" text NULL, \"CheckDTimeUTC\" timestamp NULL, \"ApprovedDTimeUTC\" timestamp NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractUserAccesses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"EMail\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractSendHists\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"UserToken\" text NULL, \"UserName\" text NULL, \"DTimeSend\" timestamp NOT NULL DEFAULT now(), \"ChannelType\" text NOT NULL DEFAULT 'EMAIL', \"BulletinType\" text NOT NULL DEFAULT 'CONTRACT', \"InfoReceive\" text NOT NULL DEFAULT '', \"PartyName\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"FinishedContractReasons\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractFinishReasonCode\" text NOT NULL DEFAULT '', \"ContractFinishReasonName\" text NOT NULL DEFAULT '', \"FinishType\" text NULL, \"FinishDescription\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            // Wave 2 — Mst_Product
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductTypeMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductType\" text NOT NULL DEFAULT 'PRODUCT', \"ProductTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductGrpCode\" text NOT NULL DEFAULT '', \"ProductGrpCodeParent\" text NULL, \"ProductGrpName\" text NOT NULL DEFAULT '', \"ProductGrpDesc\" text NULL, \"BrandCode\" text NULL, \"ProductGrpLevel\" integer NOT NULL DEFAULT 0, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductBrands\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"BrandCode\" text NOT NULL DEFAULT '', \"BrandName\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"VatRates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"VATRateCode\" text NOT NULL DEFAULT '', \"VATRate\" numeric(10,2) NOT NULL DEFAULT 0, \"VATDesc\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductAttributes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"AttributeCode\" text NOT NULL DEFAULT '', \"AttributeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductDynamicFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Code\" text NOT NULL DEFAULT '', \"Title\" text NOT NULL DEFAULT '', \"ControlType\" integer NOT NULL DEFAULT 1, \"DataType\" integer NOT NULL DEFAULT 1, \"DefaultValue\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"Products\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductLevelSys\" text NOT NULL DEFAULT 'ROOTPRD', \"ProductCodeUser\" text NOT NULL DEFAULT '', \"BrandCode\" text NULL, \"BrandName\" text NULL, \"ProductType\" text NOT NULL DEFAULT 'PRODUCT', \"ProductTypeName\" text NULL, \"ProductGrpCode\" text NOT NULL DEFAULT '', \"ProductGrpName\" text NULL, \"ProductName\" text NOT NULL DEFAULT '', \"ProductNameEN\" text NULL, \"ProductBarCode\" text NULL, \"ProductCodeNetwork\" text NULL, \"ProductCodeBase\" text NULL, \"ProductCodeRoot\" text NULL, \"ProductDelType\" text NULL, \"FlagSerial\" boolean NOT NULL DEFAULT false, \"FlagLot\" boolean NOT NULL DEFAULT false, \"FlagFG\" boolean NOT NULL DEFAULT false, \"ValConvert\" numeric(18,4) NOT NULL DEFAULT 1, \"VATRateCode\" text NULL, \"VATRate\" numeric(10,2) NOT NULL DEFAULT 0, \"UnitCode\" text NULL, \"FlagSell\" boolean NOT NULL DEFAULT true, \"FlagBuy\" boolean NOT NULL DEFAULT true, \"UPBuy\" numeric(18,2) NOT NULL DEFAULT 0, \"UPSell\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyMaxSt\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyMinSt\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyEffSt\" numeric(18,2) NOT NULL DEFAULT 0, \"ListOfPrdDynamicFieldValue\" text NULL, \"ProductStd\" text NULL, \"ProductExpiry\" text NULL, \"ProductQuyCach\" text NULL, \"ProductMnfUrl\" text NULL, \"ProductIntro\" text NULL, \"ProductUserGuide\" text NULL, \"ProductDrawing\" text NULL, \"ProductOrigin\" text NULL, \"CustomField1\" text NULL, \"CustomField2\" text NULL, \"CustomField3\" text NULL, \"CustomField4\" text NULL, \"CustomField5\" text NULL, \"Remark\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"SolutionCode\" text NULL, \"CodeGuid\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Products_OrgId_ProductCode\" ON minicontract.\"Products\" (\"OrgId\", \"ProductCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductImages\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductId\" integer NOT NULL, \"Idx\" integer NOT NULL DEFAULT 0, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductImagePath\" text NOT NULL DEFAULT '', \"ProductImageSpec\" text NULL, \"FlagIsImagePath\" boolean NOT NULL DEFAULT true, \"ProductImageName\" text NULL, \"ProductImageDesc\" text NULL, \"FlagPrimaryImage\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductId\" integer NOT NULL, \"Idx\" integer NOT NULL DEFAULT 0, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductFileSpec\" text NULL, \"ProductFilePath\" text NOT NULL DEFAULT '', \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, \"ProductFileName\" text NOT NULL DEFAULT '', \"ProductFileDesc\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductAttributeValues\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductId\" integer NOT NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"AttributeCode\" text NOT NULL DEFAULT '', \"AttributeName\" text NULL, \"AttributeValue\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true)",
            // Wave 3 — Chi nhánh / CKS, Khách hàng, Người dùng
            "CREATE TABLE IF NOT EXISTS minicontract.\"OrgBranches\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrgCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"MST\" text NOT NULL DEFAULT '', \"MSTParent\" text NULL, \"NNTFullName\" text NOT NULL DEFAULT '', \"NNTShortName\" text NULL, \"NNTAddress\" text NOT NULL DEFAULT '', \"NNTPhone\" text NULL, \"NNTMobile\" text NULL, \"NNTFax\" text NULL, \"ProvinceCode\" text NULL, \"ProvinceName\" text NULL, \"DistrictCode\" text NULL, \"DistrictName\" text NULL, \"AreaCode\" text NULL, \"AreaName\" text NULL, \"DLCode\" text NULL, \"BizType\" text NULL, \"BizFieldCode\" text NULL, \"BizSizeCode\" text NULL, \"PresentBy\" text NOT NULL DEFAULT '', \"NNTPosition\" text NULL, \"PresentIDNo\" text NULL, \"PresentIDType\" text NULL, \"GovTaxID\" text NULL, \"ContactName\" text NOT NULL DEFAULT '', \"ContactPhone\" text NULL, \"ContactEmail\" text NOT NULL DEFAULT '', \"Website\" text NULL, \"AccNo\" text NULL, \"AccHolder\" text NULL, \"BankName\" text NULL, \"SignType\" text NULL, \"CANumber\" text NULL, \"CAOrg\" text NULL, \"CAEffDTimeUTCStart\" timestamp NULL, \"CAEffDTimeUTCEnd\" timestamp NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OrgBranches_OrgId_MST\" ON minicontract.\"OrgBranches\" (\"OrgId\", \"MST\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"OrgSignConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrgBranchId\" integer NOT NULL, \"OrgCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"SignType\" text NOT NULL DEFAULT 'USBTOKEN', \"CANumber\" text NULL, \"CAOrg\" text NULL, \"CAEffDTimeUTCStart\" timestamp NULL, \"CAEffDTimeUTCEnd\" timestamp NULL, \"CTSPath\" text NULL, \"CTSPwd\" text NULL, \"ServerSignFilePath\" text NULL, \"ServerSignPassword\" text NULL, \"SupplierCode\" text NULL, \"RemoteSignAgreementUUID\" text NULL, \"RemoteSignPassCode\" text NULL, \"AuthenCode\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdateBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerGrpCode\" text NOT NULL DEFAULT '', \"CustomerGrpName\" text NOT NULL DEFAULT '', \"CustomerGrpDesc\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerTypeMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerType\" text NOT NULL DEFAULT '', \"CustomerTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerSources\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerSourceCode\" text NOT NULL DEFAULT '', \"CustomerSourceName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"Customers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NULL, \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"CustomerCode\" text NOT NULL DEFAULT '', \"CustomerType\" text NULL, \"CustomerTypeName\" text NULL, \"CustomerGrpCode\" text NULL, \"CustomerGrpName\" text NULL, \"CustomerSourceCode\" text NULL, \"CustomerSourceName\" text NULL, \"CustomerName\" text NOT NULL DEFAULT '', \"CustomerNameEN\" text NULL, \"CustomerGender\" text NULL, \"CustomerPhoneNo\" text NULL, \"CustomerMobilePhone\" text NULL, \"CustomerAddress\" text NULL, \"CustomerEmail\" text NULL, \"CustomerDateOfBirth\" timestamp NULL, \"ProvinceCode\" text NULL, \"ProvinceName\" text NULL, \"DistrictCode\" text NULL, \"DistrictName\" text NULL, \"WardCode\" text NULL, \"WardName\" text NULL, \"AreaCode\" text NULL, \"AreaName\" text NULL, \"GovIDType\" text NULL, \"GovIDCardNo\" text NULL, \"TaxCode\" text NULL, \"MST\" text NULL, \"BankCode\" text NULL, \"BankName\" text NULL, \"BankAccountNo\" text NULL, \"RepresentName\" text NULL, \"RepresentPosition\" text NULL, \"UserCodeOwner\" text NULL, \"ContactName\" text NULL, \"ContactPhone\" text NULL, \"ContactEmail\" text NULL, \"Fax\" text NULL, \"Facebook\" text NULL, \"InvoiceCustomerName\" text NULL, \"InvoiceCustomerAddress\" text NULL, \"InvoiceOrgName\" text NULL, \"InvoiceEmailSend\" text NULL, \"FlagDealer\" boolean NOT NULL DEFAULT false, \"FlagSupplier\" boolean NOT NULL DEFAULT false, \"FlagEndUser\" boolean NOT NULL DEFAULT false, \"FlagShipper\" boolean NOT NULL DEFAULT false, \"FlagBank\" boolean NOT NULL DEFAULT false, \"FlagInsurrance\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Customers_OrgId_CustomerCode\" ON minicontract.\"Customers\" (\"OrgId\", \"CustomerCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysUsers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NULL, \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"UserPasswordHash\" text NOT NULL DEFAULT '', \"PhoneNo\" text NULL, \"EMail\" text NULL, \"MST\" text NULL, \"OrganCode\" text NULL, \"DepartmentCode\" text NULL, \"DepartmentName\" text NULL, \"Position\" text NULL, \"UserType\" text NOT NULL DEFAULT 'User', \"Avatar\" text NULL, \"UUID\" text NULL, \"FlagDLAdmin\" boolean NOT NULL DEFAULT false, \"FlagSysAdmin\" boolean NOT NULL DEFAULT false, \"FlagNNTAdmin\" boolean NOT NULL DEFAULT false, \"FlagViewOrgCreate\" boolean NOT NULL DEFAULT true, \"FlagViewOtherOrgCreate\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"ACId\" text NULL, \"ACLanguage\" text NULL, \"ACTimeZone\" text NULL, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUsers_OrgId_UserCode\" ON minicontract.\"SysUsers\" (\"OrgId\", \"UserCode\")",
            // Wave 5 — Mẫu hợp đồng (Contract_TempContract) & Thành phần hàng hóa (Prd_BOM)
            "CREATE TABLE IF NOT EXISTS minicontract.\"TempContracts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TContractCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"OrgCode\" text NULL, \"ContractType\" text NULL, \"TypeId\" integer NULL, \"TContracName\" text NOT NULL DEFAULT '', \"ContractName\" text NULL, \"TContractBody\" text NULL, \"TContractFileName\" text NULL, \"TContractFilePath\" text NULL, \"TContractFileVersion\" text NULL, \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, \"FlagCreatePartnerSignFirst\" boolean NOT NULL DEFAULT false, \"FlagCheckOrderSign\" boolean NOT NULL DEFAULT false, \"FlagSysGenAccessKey\" boolean NOT NULL DEFAULT false, \"Remark\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_TempContracts_OrgId_TContractCode\" ON minicontract.\"TempContracts\" (\"OrgId\", \"TContractCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"TempContractParties\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TempContractId\" integer NOT NULL, \"TContractCode\" text NOT NULL DEFAULT '', \"PartyCode\" text NOT NULL DEFAULT 'PARTY_A', \"CustomerCodeSys\" text NULL, \"CustomerCode\" text NULL, \"CustomerName\" text NULL, \"MST\" text NULL, \"CustomerAddress\" text NULL, \"CustomerEmail\" text NULL, \"CustomerPhoneNo\" text NULL, \"CustomerWebsite\" text NULL, \"BankAccountNo\" text NULL, \"BankCode\" text NULL, \"BankName\" text NULL, \"RepresentName\" text NULL, \"RepresentPosition\" text NULL, \"Description\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"TempContractUsers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TempContractId\" integer NOT NULL, \"TContractCode\" text NOT NULL DEFAULT '', \"PartyCode\" text NOT NULL DEFAULT 'PARTY_A', \"Idx\" integer NOT NULL DEFAULT 1, \"UserCodeSysSign\" text NULL, \"UserCodeSign\" text NULL, \"UserNameSign\" text NOT NULL DEFAULT '', \"UserEmail\" text NULL, \"UserPhone\" text NULL, \"UserZalo\" text NULL, \"AccessKey\" text NULL, \"SignDetailJson\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"TempContractElements\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TempContractId\" integer NOT NULL, \"TContractCode\" text NOT NULL DEFAULT '', \"ElementId\" text NOT NULL DEFAULT '', \"SignByCode\" text NULL, \"DataType\" text NULL, \"ElementType\" text NOT NULL DEFAULT 'DIGITAL', \"ParamContractCode\" text NULL, \"ElementCode\" text NULL, \"ElementName\" text NULL, \"ElementDes\" text NULL, \"ElementTypeValue\" text NULL, \"PageIdx\" integer NOT NULL DEFAULT 1, \"ElementX\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementY\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementWidth\" numeric(10,2) NOT NULL DEFAULT 180, \"ElementHeight\" numeric(10,2) NOT NULL DEFAULT 60, \"PageWidth\" numeric(10,2) NOT NULL DEFAULT 595, \"PageHeight\" numeric(10,2) NOT NULL DEFAULT 842, \"ElementImageName\" text NULL, \"FlagIsFilePath\" text NULL, \"SignTypeCTS\" text NULL, \"ElementJson\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"TempContractFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TempContractId\" integer NOT NULL, \"TContractCode\" text NOT NULL DEFAULT '', \"Idx\" integer NOT NULL DEFAULT 0, \"ContractFileName\" text NOT NULL DEFAULT '', \"ContractFilePath\" text NULL, \"ContractFileDesc\" text NULL, \"RefDocType\" text NULL, \"FlagPublic\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductBoms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ParentProductId\" integer NOT NULL, \"ProductCodeParent\" text NOT NULL DEFAULT '', \"ComponentProductId\" integer NOT NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductCodeUser\" text NULL, \"ProductName\" text NULL, \"UnitCode\" text NULL, \"Qty\" numeric(18,4) NOT NULL DEFAULT 1, \"UPBuy\" numeric(18,2) NOT NULL DEFAULT 0, \"UPSell\" numeric(18,2) NOT NULL DEFAULT 0, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProductBoms_OrgId_ParentProductId_ProductCode\" ON minicontract.\"ProductBoms\" (\"OrgId\", \"ParentProductId\", \"ProductCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ParamContractElements\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ParamContractCode\" text NOT NULL DEFAULT '', \"ParamContractName\" text NOT NULL DEFAULT '', \"ParamContractType\" text NULL, \"ParamContractDes\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ParamContractElements_OrgId_ParamContractCode\" ON minicontract.\"ParamContractElements\" (\"OrgId\", \"ParamContractCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractBatchResults\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"BatchGuid\" text NOT NULL DEFAULT '', \"ActionType\" text NOT NULL DEFAULT 'SAVEDRAFT', \"ContractId\" integer NULL, \"ContractCode\" text NULL, \"ContractNo\" text NULL, \"ApprDTimeUTC\" timestamp NULL, \"CustomerCode\" text NULL, \"CustomerMST\" text NULL, \"CustomerName\" text NULL, \"CustomerEmail\" text NULL, \"CustomerPhoneNo\" text NULL, \"PartyCode\" text NULL, \"UserNameSign\" text NULL, \"UserEmail\" text NULL, \"UserPhone\" text NULL, \"UserToken\" text NULL, \"ChannelType\" text NULL, \"Message\" text NOT NULL DEFAULT 'OK', \"Detail\" text NULL, \"FlagResult\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractBatchResults_OrgId_BatchGuid\" ON minicontract.\"ContractBatchResults\" (\"OrgId\", \"BatchGuid\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractClauseTemplates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ClauseCode\" text NOT NULL DEFAULT '', \"Title\" text NOT NULL DEFAULT '', \"Category\" text NOT NULL DEFAULT 'GENERAL', \"VersionNo\" integer NOT NULL DEFAULT 1, \"VersionTag\" text NOT NULL DEFAULT 'v1.0', \"Body\" text NOT NULL DEFAULT '', \"ChangeSummary\" text NULL, \"IsCurrent\" boolean NOT NULL DEFAULT true, \"EffectiveFrom\" timestamp NOT NULL DEFAULT now(), \"Author\" text NOT NULL DEFAULT 'system', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractClauseTemplates_OrgId_ClauseCode_VersionNo\" ON minicontract.\"ContractClauseTemplates\" (\"OrgId\", \"ClauseCode\", \"VersionNo\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractBulkSignAudits\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"BatchGuid\" text NOT NULL DEFAULT '', \"SignMode\" text NOT NULL DEFAULT 'USBTOKEN', \"TotalContracts\" integer NOT NULL DEFAULT 0, \"SuccessCount\" integer NOT NULL DEFAULT 0, \"FailedCount\" integer NOT NULL DEFAULT 0, \"Actor\" text NOT NULL DEFAULT 'api', \"CertSerial\" text NULL, \"ContractCodesSummary\" text NULL, \"ExecutedAtUtc\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractBulkSignAudits_OrgId_BatchGuid\" ON minicontract.\"ContractBulkSignAudits\" (\"OrgId\", \"BatchGuid\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractWorkflowAudits\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"FromStage\" text NOT NULL DEFAULT 'Draft', \"ToStage\" text NOT NULL DEFAULT 'LegalReview', \"SigningMode\" text NOT NULL DEFAULT 'SEQUENTIAL', \"Action\" text NOT NULL DEFAULT 'TRANSITION', \"Actor\" text NOT NULL DEFAULT 'api', \"Note\" text NULL, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractWorkflowAudits_OrgId_ContractId\" ON minicontract.\"ContractWorkflowAudits\" (\"OrgId\", \"ContractId\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"EmailGatewayConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Provider\" text NOT NULL DEFAULT 'BREVO', \"ApiKey\" text NULL, \"SenderEmail\" text NULL, \"SenderName\" text NULL, \"ReplyToEmail\" text NULL, \"SmtpHost\" text NULL, \"SmtpPort\" integer NULL, \"SmtpUser\" text NULL, \"SmtpPass\" text NULL, \"UpdatedBy\" text NULL, \"UpdatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_EmailGatewayConfigs_OrgId\" ON minicontract.\"EmailGatewayConfigs\" (\"OrgId\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"DocumentSignatureFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DocumentId\" integer NOT NULL, \"RecipientId\" integer NULL, \"FieldKey\" text NOT NULL DEFAULT '', \"FieldType\" text NOT NULL DEFAULT 'Signature', \"PageNo\" integer NOT NULL DEFAULT 1, \"XRatio\" double precision NOT NULL DEFAULT 0, \"YRatio\" double precision NOT NULL DEFAULT 0, \"WidthRatio\" double precision NOT NULL DEFAULT 0.3, \"HeightRatio\" double precision NOT NULL DEFAULT 0.08, \"Required\" boolean NOT NULL DEFAULT true, \"SignerRole\" text NOT NULL DEFAULT 'PARTY_A', \"SignerName\" text NOT NULL DEFAULT '', \"Label\" text NOT NULL DEFAULT '', \"TextValue\" text NULL, \"SignatureImageBase64\" text NULL, \"CertSerial\" text NULL, \"SignedAtUtc\" timestamp NULL, \"ExternalMiniSignEnvelopeId\" text NULL, \"SyncedToMiniSignAtUtc\" timestamp NULL, \"UpdatedAtUtc\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DocumentSignatureFields_OrgId_DocumentId_FieldKey\" ON minicontract.\"DocumentSignatureFields\" (\"OrgId\", \"DocumentId\", \"FieldKey\")"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var (name, _, pgType) in ContractTypeCols)
            sql.Add($"ALTER TABLE minicontract.\"ContractTypes\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in ContractCols)
            sql.Add($"ALTER TABLE minicontract.\"Contracts\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in PartyCols)
            sql.Add($"ALTER TABLE minicontract.\"Parties\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in ElementCols)
            sql.Add($"ALTER TABLE minicontract.\"ContractElements\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in SendHistCols)
            sql.Add($"ALTER TABLE minicontract.\"ContractSendHists\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in SignatureCols)
            sql.Add($"ALTER TABLE minicontract.\"Signatures\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in CustomerCols)
            sql.Add($"ALTER TABLE minicontract.\"Customers\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in ParamContractElementCols)
            sql.Add($"ALTER TABLE minicontract.\"ParamContractElements\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("MiniContract PG DDL: " + ex.Message); }
    }

    private static async Task SeedWave6Async(AppDbContext db)
    {
        if (!await db.ParamContractElements.AnyAsync())
        {
            db.ParamContractElements.AddRange(
                new ParamContractElement { ParamContractCode = "INPUT", ParamContractName = "Nhập trực tiếp", ParamContractType = "TEXT", ParamContractDes = "Giá trị nhập tay trên hợp đồng", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "CONTRACTNO", ParamContractName = "Số hợp đồng", ParamContractType = "CONTRACTNO", ParamContractDes = "Tự động lấy số hợp đồng", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "CONTRACTDATE", ParamContractName = "Ngày hợp đồng", ParamContractType = "CONTRACTDATE", ParamContractDes = "Tự động lấy ngày hợp đồng", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "PARTY_A_NAME", ParamContractName = "Tên đơn vị Bên A", ParamContractType = "TEXT", ParamContractDes = "Tên tổ chức tạo hợp đồng", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "PARTY_B_NAME", ParamContractName = "Tên đối tác Bên B", ParamContractType = "TEXT", ParamContractDes = "Tên đối tác ký kết", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "PARTY_B_MST", ParamContractName = "MST đối tác Bên B", ParamContractType = "TEXT", ParamContractDes = "Mã số thuế / CCCD đối tác", FlagActive = true, LUBy = "seed" },
                new ParamContractElement { ParamContractCode = "VAL_CONTRACT", ParamContractName = "Giá trị hợp đồng", ParamContractType = "NUMBER", ParamContractDes = "Tổng giá trị hợp đồng", FlagActive = true, LUBy = "seed" });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedWave7Async(AppDbContext db)
    {
        // Đảm bảo có ít nhất 1 hợp đồng đã ký hoàn tất & đang thực hiện (CONFIRMED + PROCESSING) để BindDataContractRefNo lọc được ngay
        if (!await db.Contracts.AnyAsync(c =>
            c.Status == ContractStatus.Completed &&
            c.EffStatus == EffStatus.Processing &&
            !c.FlagContractAnnex))
        {
            var dlType = await db.ContractTypes.FirstOrDefaultAsync(t => t.Code == "DL")
                ?? await db.ContractTypes.FirstOrDefaultAsync();
            var refContract = new Contract
            {
                NetworkID = "NET01",
                Code = "HD2605-REF1",
                ContractNo = "DL-2026-REF01",
                TContractCode = "MAU-DL-01",
                TContracName = "Mẫu Hợp đồng đại lý",
                Title = "Hợp đồng nguyên tắc đại lý phân phối 2026 (HĐ gốc)",
                TypeId = dlType?.Id,
                Body = "Hợp đồng nguyên tắc đang hiệu lực làm căn cứ ký phụ lục.",
                Value = 500_000_000m,
                CurrencyCode = "VND",
                CurrencyName = "Việt Nam Đồng",
                CurrencyRate = 1m,
                ValExchange = 500_000_000m,
                ValPaymented = 150_000_000m,
                ValRemain = 350_000_000m,
                Status = ContractStatus.Completed,
                EffStatus = EffStatus.Processing,
                ContractDate = DateTime.Now.Date.AddDays(-15),
                EffDateStart = DateTime.Now.Date.AddDays(-15),
                EffDateEnd = DateTime.Now.Date.AddYears(1),
                SentAt = DateTime.Now.AddDays(-14),
                ApprAt = DateTime.Now.AddDays(-13),
                ApprBy = "Công ty HTC",
                CompletedAt = DateTime.Now.AddDays(-13),
                ConfirmBy = "Đại lý Thăng Long",
                ContractFileName = "HD2605-REF1.pdf",
                ContractFilePath = "/Contract/Pdf/5",
                ContractFileVersion = "1.0",
                FlagOrgCreate = true,
                FlagElement = true,
                FlagActive = true,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                SignType = "SERVER",
                NNTFullName = "Công ty HTC",
                ContactName = "Phòng Pháp chế",
                UserNameCreate = "Quản trị viên",
                PositionCreate = "Trưởng phòng",
                PhoneNoCreate = "0901000001",
                EMailCreate = "htc@corp.vn",
                CreatedBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-15)
            };
            refContract.Parties.Add(new ContractParty
            {
                PartyCode = "PARTY_A",
                Role = PartyRole.PartyA,
                FlagOrgCreate = true,
                Name = "Công ty HTC",
                CustomerName = "Công ty HTC",
                UserNameSign = "Công ty HTC",
                SignPosition = "Giám đốc",
                TaxCode = "0100112233",
                Email = "htc@corp.vn",
                UserEmail = "htc@corp.vn",
                SignOrder = 1,
                HasSigned = true,
                SignedAt = DateTime.Now.AddDays(-13),
                ContractPartyStatus = "CONFIRMED",
                UserSignStatus = "CONFIRMED",
                UserToken = "TK-REF1-PA",
                ValContract = 500_000_000m,
                ValPaymented = 150_000_000m,
                ValRemain = 350_000_000m,
                ValExchange = 500_000_000m
            });
            refContract.Parties.Add(new ContractParty
            {
                PartyCode = "PARTY_B1",
                Role = PartyRole.PartyB,
                FlagOrgCreate = false,
                Name = "Đại lý Thăng Long",
                CustomerName = "Công ty TNHH Đại lý Thăng Long",
                UserNameSign = "Trần Minh Tuấn",
                SignPosition = "Phó Giám đốc",
                TaxCode = "0108899001",
                Email = "thanglong@dl.vn",
                UserEmail = "thanglong@dl.vn",
                SignOrder = 2,
                HasSigned = true,
                SignedAt = DateTime.Now.AddDays(-13),
                ContractPartyStatus = "CONFIRMED",
                UserSignStatus = "CONFIRMED",
                UserToken = "TK-REF1-PB1",
                ValContract = 500_000_000m,
                ValPaymented = 150_000_000m,
                ValRemain = 350_000_000m,
                ValExchange = 500_000_000m
            });
            db.Contracts.Add(refContract);
            await db.SaveChangesAsync();
        }

        await SeedEnterpriseProAsync(db);
    }

    /// <summary>
    /// Đảm bảo bảng &amp; chỉ mục cho phân hệ Thu cước định kỳ / Hóa đơn ĐT tồn tại trên SQLite và PostgreSQL đã tạo trước đó.
    /// </summary>
    public static async Task EnsureSubscriptionTablesAsync(AppDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            var ddl = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "ContractSubscriptionSchedules" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractSubscriptionSchedules" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "SubscriptionCode" TEXT NOT NULL DEFAULT '',
                    "ContractCode" TEXT NOT NULL DEFAULT '',
                    "CustomerCode" TEXT NOT NULL DEFAULT '',
                    "CustomerName" TEXT NOT NULL DEFAULT '',
                    "PlanName" TEXT NOT NULL DEFAULT '',
                    "BillingCycle" TEXT NOT NULL DEFAULT 'Monthly',
                    "AmountVnd" TEXT NOT NULL DEFAULT '0',
                    "VatRatePct" TEXT NOT NULL DEFAULT '10',
                    "NextRunDateUtc" TEXT NOT NULL DEFAULT '',
                    "LastInvoicedPeriod" TEXT NULL,
                    "IssuedCount" INTEGER NOT NULL DEFAULT 0,
                    "Status" TEXT NOT NULL DEFAULT 'Active',
                    "AutoIssueTt78" INTEGER NOT NULL DEFAULT 1,
                    "CreatedAtUtc" TEXT NOT NULL DEFAULT ''
                );
                """,
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContractSubscriptionSchedules_OrgId_SubscriptionCode"
                ON "ContractSubscriptionSchedules" ("OrgId", "SubscriptionCode");
                """,
                """
                CREATE INDEX IF NOT EXISTS "IX_ContractSubscriptionSchedules_OrgId_Status_NextRunDateUtc"
                ON "ContractSubscriptionSchedules" ("OrgId", "Status", "NextRunDateUtc");
                """,
                """
                CREATE TABLE IF NOT EXISTS "SubscriptionInvoiceRuns" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_SubscriptionInvoiceRuns" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "SubscriptionId" INTEGER NOT NULL,
                    "SubscriptionCode" TEXT NOT NULL DEFAULT '',
                    "PeriodKey" TEXT NOT NULL DEFAULT '',
                    "InvoiceNo" TEXT NOT NULL DEFAULT '',
                    "NetAmountVnd" TEXT NOT NULL DEFAULT '0',
                    "VatAmountVnd" TEXT NOT NULL DEFAULT '0',
                    "TotalAmountVnd" TEXT NOT NULL DEFAULT '0',
                    "Status" TEXT NOT NULL DEFAULT 'Issued',
                    "IssuedAtUtc" TEXT NOT NULL DEFAULT ''
                );
                """,
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_SubscriptionInvoiceRuns_OrgId_SubscriptionId_PeriodKey"
                ON "SubscriptionInvoiceRuns" ("OrgId", "SubscriptionId", "PeriodKey");
                """,
                """
                CREATE INDEX IF NOT EXISTS "IX_SubscriptionInvoiceRuns_OrgId_IssuedAtUtc"
                ON "SubscriptionInvoiceRuns" ("OrgId", "IssuedAtUtc");
                """
            };
            foreach (var s in ddl)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = s;
                await cmd.ExecuteNonQueryAsync();
            }
            return;
        }

        if (db.Database.IsNpgsql())
        {
            var pgDdl = new[]
            {
                "CREATE TABLE IF NOT EXISTS minicontract.\"ContractSubscriptionSchedules\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SubscriptionCode\" text NOT NULL DEFAULT '', \"ContractCode\" text NOT NULL DEFAULT '', \"CustomerCode\" text NOT NULL DEFAULT '', \"CustomerName\" text NOT NULL DEFAULT '', \"PlanName\" text NOT NULL DEFAULT '', \"BillingCycle\" text NOT NULL DEFAULT 'Monthly', \"AmountVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRatePct\" numeric(5,2) NOT NULL DEFAULT 10, \"NextRunDateUtc\" timestamp NOT NULL DEFAULT now(), \"LastInvoicedPeriod\" text NULL, \"IssuedCount\" integer NOT NULL DEFAULT 0, \"Status\" text NOT NULL DEFAULT 'Active', \"AutoIssueTt78\" boolean NOT NULL DEFAULT true, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now())",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractSubscriptionSchedules_OrgId_SubscriptionCode\" ON minicontract.\"ContractSubscriptionSchedules\" (\"OrgId\", \"SubscriptionCode\")",
                "CREATE INDEX IF NOT EXISTS \"IX_ContractSubscriptionSchedules_OrgId_Status_NextRunDateUtc\" ON minicontract.\"ContractSubscriptionSchedules\" (\"OrgId\", \"Status\", \"NextRunDateUtc\")",
                "CREATE TABLE IF NOT EXISTS minicontract.\"SubscriptionInvoiceRuns\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SubscriptionId\" bigint NOT NULL, \"SubscriptionCode\" text NOT NULL DEFAULT '', \"PeriodKey\" text NOT NULL DEFAULT '', \"InvoiceNo\" text NOT NULL DEFAULT '', \"NetAmountVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"VatAmountVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmountVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"Status\" text NOT NULL DEFAULT 'Issued', \"IssuedAtUtc\" timestamp NOT NULL DEFAULT now())",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SubscriptionInvoiceRuns_OrgId_SubscriptionId_PeriodKey\" ON minicontract.\"SubscriptionInvoiceRuns\" (\"OrgId\", \"SubscriptionId\", \"PeriodKey\")",
                "CREATE INDEX IF NOT EXISTS \"IX_SubscriptionInvoiceRuns_OrgId_IssuedAtUtc\" ON minicontract.\"SubscriptionInvoiceRuns\" (\"OrgId\", \"IssuedAtUtc\")"
            };
            foreach (var s in pgDdl)
            {
                try { await db.Database.ExecuteSqlRawAsync(s); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("MiniContract Subscription PG DDL: " + ex.Message); }
            }
        }
    }

    private static async Task SeedSubscriptionBillingAsync(AppDbContext db)
    {
        if (await db.ContractSubscriptionSchedules.AnyAsync()) return;

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevMonthDate = monthStart.AddMonths(-1);
        var qStartMonth = ((now.Month - 1) / 3) * 3 + 1;
        var quarterStart = new DateTime(now.Year, qStartMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevQuarterDate = quarterStart.AddMonths(-3);
        var prevQuarterNo = (prevQuarterDate.Month - 1) / 3 + 1;
        var nextYearStart = new DateTime(now.Year + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var sub1 = new ContractSubscriptionSchedule
        {
            SubscriptionCode = "SUB-2026-001",
            ContractCode = "HD2605-0001",
            CustomerCode = "KH-THANGLONG",
            CustomerName = "Công ty TNHH Đại lý Thăng Long",
            PlanName = "Gói eSign Doanh nghiệp — 500 HĐ/tháng",
            BillingCycle = "Monthly",
            AmountVnd = 12_000_000m,
            VatRatePct = 10m,
            NextRunDateUtc = monthStart,
            LastInvoicedPeriod = prevMonthDate.ToString("yyyy-MM"),
            IssuedCount = 1,
            Status = "Active",
            AutoIssueTt78 = true,
            CreatedAtUtc = now.AddDays(-35)
        };
        var sub2 = new ContractSubscriptionSchedule
        {
            SubscriptionCode = "SUB-2026-002",
            ContractCode = "HD2605-0002",
            CustomerCode = "KH-BACHA",
            CustomerName = "Công ty Cổ phần Logistics Bắc Hà",
            PlanName = "Gói SLA Hạ tầng API & Hóa đơn ĐT TT78",
            BillingCycle = "Quarterly",
            AmountVnd = 36_000_000m,
            VatRatePct = 8m,
            NextRunDateUtc = quarterStart,
            LastInvoicedPeriod = $"{prevQuarterDate.Year}-Q{prevQuarterNo}",
            IssuedCount = 1,
            Status = "Active",
            AutoIssueTt78 = true,
            CreatedAtUtc = now.AddDays(-95)
        };
        var sub3 = new ContractSubscriptionSchedule
        {
            SubscriptionCode = "SUB-2026-003",
            ContractCode = "HD2605-REF1",
            CustomerCode = "KH-SAIGONXANH",
            CustomerName = "Công ty Cổ phần Thương mại Sài Gòn Xanh",
            PlanName = "Gói Bảo trì Hệ thống & Chứng thư số HSM Năm",
            BillingCycle = "Yearly",
            AmountVnd = 96_000_000m,
            VatRatePct = 10m,
            NextRunDateUtc = nextYearStart,
            LastInvoicedPeriod = now.ToString("yyyy"),
            IssuedCount = 1,
            Status = "Active",
            AutoIssueTt78 = true,
            CreatedAtUtc = now.AddDays(-60)
        };
        var sub4 = new ContractSubscriptionSchedule
        {
            SubscriptionCode = "SUB-2026-004",
            ContractCode = "HD2605-0004",
            CustomerCode = "KH-MIENTRUNG",
            CustomerName = "Công ty TNHH Thiết bị Y tế Miền Trung",
            PlanName = "Gói Cổng Ký Khách hàng Mở rộng (Tạm ngưng)",
            BillingCycle = "Monthly",
            AmountVnd = 6_500_000m,
            VatRatePct = 10m,
            NextRunDateUtc = monthStart,
            LastInvoicedPeriod = prevMonthDate.ToString("yyyy-MM"),
            IssuedCount = 1,
            Status = "Paused",
            AutoIssueTt78 = false,
            CreatedAtUtc = now.AddDays(-45)
        };

        db.ContractSubscriptionSchedules.AddRange(sub1, sub2, sub3, sub4);
        await db.SaveChangesAsync();

        var initialRuns = new[]
        {
            new SubscriptionInvoiceRun
            {
                SubscriptionId = sub1.Id,
                SubscriptionCode = sub1.SubscriptionCode,
                PeriodKey = sub1.LastInvoicedPeriod!,
                InvoiceNo = $"1C26TVC-{sub1.Id:D4}01",
                NetAmountVnd = 12_000_000m,
                VatAmountVnd = 1_200_000m,
                TotalAmountVnd = 13_200_000m,
                Status = "Issued",
                IssuedAtUtc = prevMonthDate.AddDays(1)
            },
            new SubscriptionInvoiceRun
            {
                SubscriptionId = sub2.Id,
                SubscriptionCode = sub2.SubscriptionCode,
                PeriodKey = sub2.LastInvoicedPeriod!,
                InvoiceNo = $"1C26TVC-{sub2.Id:D4}01",
                NetAmountVnd = 36_000_000m,
                VatAmountVnd = 2_880_000m,
                TotalAmountVnd = 38_880_000m,
                Status = "Issued",
                IssuedAtUtc = prevQuarterDate.AddDays(2)
            },
            new SubscriptionInvoiceRun
            {
                SubscriptionId = sub3.Id,
                SubscriptionCode = sub3.SubscriptionCode,
                PeriodKey = sub3.LastInvoicedPeriod!,
                InvoiceNo = $"1C26TVC-{sub3.Id:D4}01",
                NetAmountVnd = 96_000_000m,
                VatAmountVnd = 9_600_000m,
                TotalAmountVnd = 105_600_000m,
                Status = "Issued",
                IssuedAtUtc = now.AddDays(-60)
            },
            new SubscriptionInvoiceRun
            {
                SubscriptionId = sub4.Id,
                SubscriptionCode = sub4.SubscriptionCode,
                PeriodKey = sub4.LastInvoicedPeriod!,
                InvoiceNo = $"1C26TVC-{sub4.Id:D4}01",
                NetAmountVnd = 6_500_000m,
                VatAmountVnd = 650_000m,
                TotalAmountVnd = 7_150_000m,
                Status = "Issued",
                IssuedAtUtc = prevMonthDate.AddDays(1)
            }
        };
        db.SubscriptionInvoiceRuns.AddRange(initialRuns);
        await db.SaveChangesAsync();
    }

    private static async Task SeedEnterpriseProAsync(AppDbContext db)
    {
        if (!await db.ContractClauseTemplates.AnyAsync())
        {
            db.ContractClauseTemplates.AddRange(
                new ContractClauseTemplate
                {
                    ClauseCode = "CL-PAY-01",
                    Title = "Điều khoản Thanh toán & Tạm ứng 30/70",
                    Category = "PAYMENT",
                    VersionNo = 1,
                    VersionTag = "v1.0",
                    Body = "Bên A thanh toán tạm ứng 30% trong vòng 07 ngày làm việc sau khi ký kết và 70% còn lại sau nghiệm thu.",
                    ChangeSummary = "Phiên bản chuẩn hóa ban đầu",
                    IsCurrent = false,
                    EffectiveFrom = DateTime.Today.AddMonths(-6),
                    Author = "legal.admin"
                },
                new ContractClauseTemplate
                {
                    ClauseCode = "CL-PAY-01",
                    Title = "Điều khoản Thanh toán & Phạt chậm trả (Chuẩn 2026)",
                    Category = "PAYMENT",
                    VersionNo = 2,
                    VersionTag = "v2.0",
                    Body = "Bên A thanh toán qua chuyển khoản ngân hàng trong vòng 10 ngày kể từ ngày nhận đủ hóa đơn điện tử TT78; lãi chậm trả 0.03%/ngày.",
                    ChangeSummary = "Cập nhật chuẩn đối chiếu hóa đơn điện tử TT78 & mức phạt chậm trả",
                    IsCurrent = true,
                    EffectiveFrom = DateTime.Today.AddDays(-15),
                    Author = "legal.director"
                },
                new ContractClauseTemplate
                {
                    ClauseCode = "CL-CONF-01",
                    Title = "Điều khoản Bảo mật Thông tin & Dữ liệu cá nhân (NĐ 13/2023)",
                    Category = "CONFIDENTIALITY",
                    VersionNo = 1,
                    VersionTag = "v1.0",
                    Body = "Hai bên cam kết bảo mật tuyệt đối dữ liệu giao dịch và tuân thủ Nghị định 13/2023/NĐ-CP về bảo vệ dữ liệu cá nhân trong 05 năm sau khi chấm dứt hợp đồng.",
                    ChangeSummary = "Phiên bản tuân thủ PDPL",
                    IsCurrent = true,
                    EffectiveFrom = DateTime.Today.AddMonths(-2),
                    Author = "compliance"
                },
                new ContractClauseTemplate
                {
                    ClauseCode = "CL-SLA-01",
                    Title = "Cam kết Chất lượng Dịch vụ SLA 99.9% & Khắc phục sự cố",
                    Category = "SLA",
                    VersionNo = 1,
                    VersionTag = "v1.0",
                    Body = "Thời gian sẵn sàng hệ thống tối thiểu 99.9%/tháng; thời gian phản hồi sự cố nghiêm trọng mức P1 tối đa 30 phút.",
                    ChangeSummary = "Chuẩn hóa SLA hạ tầng số",
                    IsCurrent = true,
                    EffectiveFrom = DateTime.Today.AddMonths(-1),
                    Author = "legal.admin"
                },
                new ContractClauseTemplate
                {
                    ClauseCode = "CL-DISPUTE-01",
                    Title = "Giải quyết Tranh chấp & Trọng tài Thương mại VIAC",
                    Category = "DISPUTE",
                    VersionNo = 1,
                    VersionTag = "v1.0",
                    Body = "Mọi tranh chấp trước tiên được giải quyết thông qua thương lượng trong 30 ngày; trường hợp không thành sẽ đưa ra Trung tâm Trọng tài Quốc tế Việt Nam (VIAC).",
                    ChangeSummary = "Mẫu giải quyết tranh chấp mặc định",
                    IsCurrent = true,
                    EffectiveFrom = DateTime.Today.AddMonths(-3),
                    Author = "legal.admin"
                });
            await db.SaveChangesAsync();
        }

        // Cập nhật trạng thái WorkflowStage & ngày hết hạn đa dạng (Expired / <=30d / 31-60d / 61-90d) cho các HĐ đang có
        var existingContracts = await db.Contracts.Include(c => c.Parties).OrderBy(c => c.Id).ToListAsync();
        var updatedAny = false;
        for (int i = 0; i < existingContracts.Count; i++)
        {
            var c = existingContracts[i];
            if (string.IsNullOrWhiteSpace(c.WorkflowStage) || c.WorkflowStage == "Draft")
            {
                c.SigningMode = i % 3 == 0 ? "PARALLEL" : "SEQUENTIAL";
                c.WorkflowStage = c.Status switch
                {
                    ContractStatus.Completed => "FullyExecuted",
                    ContractStatus.Cancelled => "Terminated",
                    ContractStatus.PartiallySigned => "WaitingPartyB",
                    ContractStatus.Sent => "WaitingPartyA",
                    _ => i == 0 ? "LegalReview" : "Draft"
                };
                if (c.WorkflowStage is "LegalReview" or "WaitingPartyA" or "WaitingPartyB" or "FullyExecuted")
                {
                    c.LegalReviewedBy ??= "legal.reviewer@vinacore.vn";
                    c.LegalReviewedAt ??= DateTime.UtcNow.AddDays(-3);
                    c.LegalReviewNote ??= "Đã thẩm định pháp lý & kiểm tra đối tác";
                }
                updatedAny = true;
            }
            // Phân bổ cửa sổ gia hạn 30/60/90d để Dashboard Gia hạn hiển thị trực quan dữ liệu thật
            if (i == 0) { c.EffDateEnd = DateTime.Today.AddDays(18); updatedAny = true; }
            else if (i == 1) { c.EffDateEnd = DateTime.Today.AddDays(45); updatedAny = true; }
            else if (i == 2) { c.EffDateEnd = DateTime.Today.AddDays(78); updatedAny = true; }
            else if (i == 3 && c.EffDateEnd > DateTime.Today) { c.EffDateEnd = DateTime.Today.AddDays(-5); updatedAny = true; }
        }
        if (updatedAny) await db.SaveChangesAsync();

        if (!await db.ContractBulkSignAudits.AnyAsync())
        {
            db.ContractBulkSignAudits.Add(new ContractBulkSignAudit
            {
                BatchGuid = "BATCH-2026-INIT01",
                SignMode = "REMOTE",
                TotalContracts = 3,
                SuccessCount = 3,
                FailedCount = 0,
                Actor = "legal.director@vinacore.vn",
                CertSerial = "5401-8899-2026-CA",
                ContractCodesSummary = string.Join(", ", existingContracts.Take(3).Select(x => x.Code)),
                ExecutedAtUtc = DateTime.UtcNow.AddDays(-2)
            });
            await db.SaveChangesAsync();
        }
    }
}
