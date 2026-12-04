using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public static class Seeder
{
    private static readonly (string Name, string SqliteType, string PgType)[] ContractCols =
    [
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
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] ContractTypeCols =
    [
        ("Description", "TEXT", "text"),
        ("FlagActive", "INTEGER NOT NULL DEFAULT 1", "boolean NOT NULL DEFAULT true"),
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
    ];

    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Contract", ApiKey = TenantContext.DefaultApiKey });
            await db.SaveChangesAsync();
        }

        if (!await db.ContractTypes.AnyAsync())
        {
            db.ContractTypes.AddRange(
                new ContractType { Name = "Hợp đồng mua bán", Code = "MB", BodyTemplate = "Bên A đồng ý bán, Bên B đồng ý mua hàng hóa/dịch vụ theo các điều khoản sau…" },
                new ContractType { Name = "Hợp đồng đại lý", Code = "DL", BodyTemplate = "Bên A ủy quyền cho Bên B làm đại lý phân phối sản phẩm trong phạm vi…" },
                new ContractType { Name = "Hợp đồng dịch vụ", Code = "DV", BodyTemplate = "Bên A cung cấp dịch vụ cho Bên B với phạm vi công việc…" },
                new ContractType { Name = "Hợp đồng lao động", Code = "LD", BodyTemplate = "Bên A (người sử dụng lao động) và Bên B (người lao động) thỏa thuận…" });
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
                        ElementSignStatus = p.signed ? "Confirmed" : "Pending",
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

        await SeedWave2Async(db);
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
                new FinishedContractReason { ContractFinishReasonCode = "F01", ContractFinishReasonName = "Hoàn thành nghĩa vụ hợp đồng", FinishType = "NORMAL", FinishDescription = "Các bên đã hoàn tất nghiệm thu và thanh toán.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F02", ContractFinishReasonName = "Thỏa thuận chấm dứt trước hạn", FinishType = "MUTUAL", FinishDescription = "Hai bên thống nhất lập biên bản thanh lý trước hạn.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F03", ContractFinishReasonName = "Hết thời hạn hiệu lực", FinishType = "EXPIRED", FinishDescription = "Hợp đồng tự động hết hiệu lực theo điều khoản thời gian.", FlagActive = true },
                new FinishedContractReason { ContractFinishReasonCode = "F04", ContractFinishReasonName = "Đơn phương chấm dứt do vi phạm", FinishType = "BREACH", FinishDescription = "Một bên vi phạm nghĩa vụ cơ bản của hợp đồng.", FlagActive = true });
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
                "ElementSignStatus" TEXT NOT NULL DEFAULT 'Pending',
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
            """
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
        await EnsureSqliteColumnsAsync(conn, "Signatures", SignatureCols);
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
        var tables = new[] { "ContractTypes", "Contracts", "Parties", "Signatures", "ContractFiles", "ContractElements" };
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minicontract.\"Orgs\" (\"ApiKey\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"Idx\" integer NOT NULL DEFAULT 0, \"ContractFileName\" text NOT NULL DEFAULT '', \"ContractFilePath\" text NULL, \"ContractFileDesc\" text NULL, \"RefDocType\" text NULL, \"FlagPublic\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractElements\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractId\" integer NOT NULL, \"PartyId\" integer NULL, \"ElementId\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"ElementType\" text NOT NULL DEFAULT 'DIGITAL', \"ElementCode\" text NULL, \"ElementName\" text NULL, \"ElementDes\" text NULL, \"PageIdx\" integer NOT NULL DEFAULT 1, \"ElementX\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementY\" numeric(10,2) NOT NULL DEFAULT 0, \"ElementWidth\" numeric(10,2) NOT NULL DEFAULT 180, \"ElementHeight\" numeric(10,2) NOT NULL DEFAULT 60, \"ElementTypeValue\" text NULL, \"ElementSignStatus\" text NOT NULL DEFAULT 'Pending', \"TimeOfSigning\" timestamp NULL, \"ConfirmBy\" text NULL, \"SignTypeCTS\" text NULL, \"SerialNumberCA\" text NULL, \"SigningReason\" text NULL)"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var (name, _, pgType) in ContractTypeCols)
            sql.Add($"ALTER TABLE minicontract.\"ContractTypes\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in ContractCols)
            sql.Add($"ALTER TABLE minicontract.\"Contracts\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in PartyCols)
            sql.Add($"ALTER TABLE minicontract.\"Parties\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in SignatureCols)
            sql.Add($"ALTER TABLE minicontract.\"Signatures\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
    }
}
