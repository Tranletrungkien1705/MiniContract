using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Khởi tạo lược đồ bảng Enterprise Closure (SQLite + Neon PostgreSQL) và nạp dữ liệu mẫu doanh nghiệp Việt Nam phong phú, idempotent.
/// </summary>
public static class EnterpriseClosureSeeder
{
    /// <summary>
    /// Tạo bảng idempotent trên SQLite hoặc Neon PostgreSQL nếu chưa tồn tại (tránh bẫy EnsureCreated).
    /// </summary>
    public static async Task MigrateAsync(AppDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            var ddls = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "ContractDocumentAssets" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractDocumentAssets" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "AssetCode" TEXT NOT NULL DEFAULT '',
                    "FolderPath" TEXT NOT NULL DEFAULT '/HopDong',
                    "FileName" TEXT NOT NULL DEFAULT '',
                    "FileUrl" TEXT NOT NULL DEFAULT '',
                    "MimeType" TEXT NOT NULL DEFAULT 'application/pdf',
                    "SizeBytes" INTEGER NOT NULL DEFAULT 0,
                    "RefContractCode" TEXT NULL,
                    "RefType" TEXT NOT NULL DEFAULT 'CONTRACT',
                    "Description" TEXT NULL,
                    "FlagPublic" INTEGER NOT NULL DEFAULT 1,
                    "FlagActive" INTEGER NOT NULL DEFAULT 1,
                    "CreateBy" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL DEFAULT '',
                    "LUBy" TEXT NULL,
                    "UpdatedAt" TEXT NULL
                );
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractDocumentAssets_OrgId_AssetCode\" ON \"ContractDocumentAssets\" (\"OrgId\", \"AssetCode\");",
                """
                CREATE TABLE IF NOT EXISTS "ESignProcessingJobs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ESignProcessingJobs" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "JobCode" TEXT NOT NULL DEFAULT '',
                    "ContractCode" TEXT NOT NULL DEFAULT '',
                    "FileName" TEXT NOT NULL DEFAULT '',
                    "SignType" TEXT NOT NULL DEFAULT 'USBTOKEN',
                    "ProgressPercent" INTEGER NOT NULL DEFAULT 0,
                    "PercentageLabel" TEXT NOT NULL DEFAULT '',
                    "Status" TEXT NOT NULL DEFAULT 'Completed',
                    "CertSubject" TEXT NULL,
                    "SerialNumberCA" TEXT NULL,
                    "ResultMessage" TEXT NULL,
                    "StartedAt" TEXT NOT NULL DEFAULT '',
                    "CompletedAt" TEXT NULL
                );
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ESignProcessingJobs_OrgId_JobCode\" ON \"ESignProcessingJobs\" (\"OrgId\", \"JobCode\");",
                """
                CREATE TABLE IF NOT EXISTS "ESignDiagnosticLogs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ESignDiagnosticLogs" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "TestCode" TEXT NOT NULL DEFAULT '',
                    "TestMode" TEXT NOT NULL DEFAULT 'DIGITAL',
                    "ContractCode" TEXT NULL,
                    "CertSubjectCN" TEXT NULL,
                    "CertTaxCode" TEXT NULL,
                    "SerialNumber" TEXT NULL,
                    "IssuerCN" TEXT NULL,
                    "LatencyMs" INTEGER NOT NULL DEFAULT 0,
                    "Success" INTEGER NOT NULL DEFAULT 1,
                    "Message" TEXT NOT NULL DEFAULT '',
                    "ExecutedBy" TEXT NULL,
                    "ExecutedAt" TEXT NOT NULL DEFAULT ''
                );
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ESignDiagnosticLogs_OrgId_TestCode\" ON \"ESignDiagnosticLogs\" (\"OrgId\", \"TestCode\");"
            };
            foreach (var sql in ddls)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync();
            }
            return;
        }

        if (db.Database.IsNpgsql())
        {
            var pgDdls = new[]
            {
                "CREATE TABLE IF NOT EXISTS minicontract.\"ContractDocumentAssets\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"AssetCode\" text NOT NULL DEFAULT '', \"FolderPath\" text NOT NULL DEFAULT '/HopDong', \"FileName\" text NOT NULL DEFAULT '', \"FileUrl\" text NOT NULL DEFAULT '', \"MimeType\" text NOT NULL DEFAULT 'application/pdf', \"SizeBytes\" bigint NOT NULL DEFAULT 0, \"RefContractCode\" text NULL, \"RefType\" text NOT NULL DEFAULT 'CONTRACT', \"Description\" text NULL, \"FlagPublic\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractDocumentAssets_OrgId_AssetCode\" ON minicontract.\"ContractDocumentAssets\" (\"OrgId\", \"AssetCode\")",
                "CREATE TABLE IF NOT EXISTS minicontract.\"ESignProcessingJobs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"JobCode\" text NOT NULL DEFAULT '', \"ContractCode\" text NOT NULL DEFAULT '', \"FileName\" text NOT NULL DEFAULT '', \"SignType\" text NOT NULL DEFAULT 'USBTOKEN', \"ProgressPercent\" integer NOT NULL DEFAULT 0, \"PercentageLabel\" text NOT NULL DEFAULT '', \"Status\" text NOT NULL DEFAULT 'Completed', \"CertSubject\" text NULL, \"SerialNumberCA\" text NULL, \"ResultMessage\" text NULL, \"StartedAt\" timestamp NOT NULL DEFAULT now(), \"CompletedAt\" timestamp NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ESignProcessingJobs_OrgId_JobCode\" ON minicontract.\"ESignProcessingJobs\" (\"OrgId\", \"JobCode\")",
                "CREATE TABLE IF NOT EXISTS minicontract.\"ESignDiagnosticLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TestCode\" text NOT NULL DEFAULT '', \"TestMode\" text NOT NULL DEFAULT 'DIGITAL', \"ContractCode\" text NULL, \"CertSubjectCN\" text NULL, \"CertTaxCode\" text NULL, \"SerialNumber\" text NULL, \"IssuerCN\" text NULL, \"LatencyMs\" integer NOT NULL DEFAULT 0, \"Success\" boolean NOT NULL DEFAULT true, \"Message\" text NOT NULL DEFAULT '', \"ExecutedBy\" text NULL, \"ExecutedAt\" timestamp NOT NULL DEFAULT now())",
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ESignDiagnosticLogs_OrgId_TestCode\" ON minicontract.\"ESignDiagnosticLogs\" (\"OrgId\", \"TestCode\")"
            };
            foreach (var sql in pgDdls)
            {
                try { await db.Database.ExecuteSqlRawAsync(sql); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("EnterpriseClosure PG DDL: " + ex.Message); }
            }
        }
    }

    /// <summary>
    /// Bổ sung dữ liệu doanh nghiệp Việt Nam thực tế (8+ loại HĐ, 10+ mẫu HĐ, 12+ đối tác, 12+ hợp đồng đa bên, kho tài liệu &amp; nhật ký ký số).
    /// </summary>
    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedContractTypesAsync(db);
        await SeedCustomersAsync(db);
        await SeedTempContractsAsync(db);
        await SeedContractsAsync(db);
        await SeedDocumentAssetsAsync(db);
        await SeedESignJobsAndDiagnosticsAsync(db);
    }

    private static async Task SeedContractTypesAsync(AppDbContext db)
    {
        var extraTypes = new[]
        {
            new ContractType
            {
                NetworkID = "NET01", Code = "NT", Name = "Hợp đồng nguyên tắc cung ứng",
                Description = "Hợp đồng khung nguyên tắc cung cấp hàng hóa và dịch vụ định kỳ",
                FlagActive = true, FlagGenContractNo = true, TypefixCode = "PREFIX", TypefixInput = "NT-2026-", SeqNumberLength = 4,
                FlagEmailContract = true, FlagSMSContract = true, FlagEmailOTP = true, FlagSMSOTP = true,
                FormCodeEmailContract = "MAIL_HD_DEFAULT", FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                BodyTemplate = "Hai bên thống nhất nguyên tắc cung ứng hàng hóa/dịch vụ theo đơn đặt hàng PO từng đợt...",
                CreateBy = "seed"
            },
            new ContractType
            {
                NetworkID = "NET01", Code = "NDA", Name = "Thỏa thuận bảo mật thông tin (NDA)",
                Description = "Cam kết bảo mật dữ liệu kỹ thuật, mã nguồn và thông tin thương mại",
                FlagActive = true, FlagGenContractNo = true, TypefixCode = "PREFIX", TypefixInput = "NDA-2026-", SeqNumberLength = 4,
                FlagEmailContract = true, FlagEmailOTP = true,
                FormCodeEmailContract = "MAIL_HD_DEFAULT", FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                BodyTemplate = "Các bên cam kết bảo mật tuyệt đối mọi thông tin mật được trao đổi trong quá trình hợp tác...",
                CreateBy = "seed"
            },
            new ContractType
            {
                NetworkID = "NET01", Code = "TH", Name = "Hợp đồng thuê văn phòng & hạ tầng",
                Description = "Hợp đồng thuê mặt bằng văn phòng, kho bãi, hạ tầng máy chủ",
                FlagActive = true, FlagGenContractNo = true, TypefixCode = "PREFIX", TypefixInput = "TH-2026-", SeqNumberLength = 4,
                FlagEmailContract = true, FlagEmailOTP = true,
                FormCodeEmailContract = "MAIL_HD_DEFAULT", FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                BodyTemplate = "Bên A đồng ý cho Bên B thuê mặt bằng/hạ tầng theo diện tích và đơn giá quy định...",
                CreateBy = "seed"
            },
            new ContractType
            {
                NetworkID = "NET01", Code = "PL", Name = "Phụ lục điều chỉnh hợp đồng",
                Description = "Phụ lục gia hạn, bổ sung hạng mục hoặc điều chỉnh giá trị hợp đồng gốc",
                FlagActive = true, FlagGenContractNo = true, TypefixCode = "PREFIX", TypefixInput = "PL-2026-", SeqNumberLength = 4,
                FlagEmailContract = true, FlagEmailOTP = true, FlagZaloContract = true,
                FormCodeEmailContract = "MAIL_HD_DEFAULT", FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                BodyTemplate = "Căn cứ Hợp đồng gốc đã ký, hai bên thống nhất ký kết Phụ lục điều chỉnh nội dung sau...",
                CreateBy = "seed"
            },
            new ContractType
            {
                NetworkID = "NET01", Code = "KT", Name = "Hợp đồng kiểm toán & tư vấn thuế",
                Description = "Hợp đồng dịch vụ kiểm toán báo cáo tài chính và tư vấn tuân thủ thuế",
                FlagActive = true, FlagGenContractNo = true, TypefixCode = "PREFIX", TypefixInput = "KT-2026-", SeqNumberLength = 4,
                FlagEmailContract = true, FlagEmailOTP = true,
                FormCodeEmailContract = "MAIL_HD_DEFAULT", FormCodeEmailOTP = "MAIL_OTP_DEFAULT",
                BodyTemplate = "Bên A thực hiện dịch vụ kiểm toán và tư vấn tuân thủ theo chuẩn mực kế toán Việt Nam...",
                CreateBy = "seed"
            }
        };

        var existingCodes = (await db.ContractTypes.Select(x => x.Code).ToListAsync())
            .Where(x => !string.IsNullOrEmpty(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = extraTypes.Where(t => !existingCodes.Contains(t.Code!)).ToList();
        if (toAdd.Count > 0)
        {
            db.ContractTypes.AddRange(toAdd);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedCustomersAsync(AppDbContext db)
    {
        var extraCustomers = new[]
        {
            BuildCust("KH-FPTIS", "Công ty TNHH Hệ thống Thông tin FPT", "0104128565", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "Số 10 Phạm Văn Bạch, Cầu Giấy, Hà Nội", "01", "Thành phố Hà Nội", "hopdong@fpt.com.vn", "02435626000", "Nguyễn Thế Phương", "Tổng Giám đốc", "VCB", "Vietcombank", "0011009988771"),
            BuildCust("KH-VIETTEL", "Tổng Công ty Giải pháp Doanh nghiệp Viettel", "0100109106", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "Số 1 Trần Hữu Dực, Nam Từ Liêm, Hà Nội", "01", "Thành phố Hà Nội", "b2b@viettel.com.vn", "02462556789", "Phạm Trung Kiên", "Phó Tổng Giám đốc", "MB", "MB Bank", "0099881122334"),
            BuildCust("KH-VNPT", "Tổng Công ty Dịch vụ Viễn thông VNPT-VinaPhone", "0106869738", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "57 Huỳnh Thúc Kháng, Đống Đa, Hà Nội", "01", "Thành phố Hà Nội", "dn@vnpt.vn", "02437731188", "Nguyễn Văn Tấn", "Giám đốc KHDN", "BIDV", "BIDV", "1201000889900"),
            BuildCust("KH-HOAPHAT", "Công ty Cổ phần Tập đoàn Hòa Phát", "0900189284", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "66 Nguyễn Du, Hai Bà Trưng, Hà Nội", "01", "Thành phố Hà Nội", "muahang@hoaphat.com.vn", "02462848666", "Nguyễn Việt Thắng", "Tổng Giám đốc", "TCB", "Techcombank", "1902113344556"),
            BuildCust("KH-MWG", "Công ty Cổ phần Đầu tư Thế Giới Di Động", "0306731335", "DL", "Đại lý", "KH-DL", "Đại lý / Nhà phân phối", "128 Trần Quang Khải, Quận 1, TP.HCM", "79", "Thành phố Hồ Chí Minh", "contract@thegioididong.com", "02838125960", "Đoàn Văn Hiểu Em", "Tổng Giám đốc", "ACB", "ACB", "2233445566778"),
            BuildCust("KH-VINAMILK", "Công ty Cổ phần Sữa Việt Nam (Vinamilk)", "0300588569", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "10 Tân Trào, Quận 7, TP.HCM", "79", "Thành phố Hồ Chí Minh", "procurement@vinamilk.com.vn", "02854155555", "Mai Kiều Liên", "Tổng Giám đốc", "VCB", "Vietcombank", "0071005566778"),
            BuildCust("KH-PNJ", "Công ty Cổ phần Vàng bạc Đá quý Phú Nhuận (PNJ)", "0300521758", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "170E Phan Đăng Lưu, Phú Nhuận, TP.HCM", "79", "Thành phố Hồ Chí Minh", "phapche@pnj.com.vn", "02839951703", "Lê Trí Thông", "Tổng Giám đốc", "VTB", "VietinBank", "1130009988776"),
            BuildCust("KH-MASAN", "Công ty Cổ phần Hàng tiêu dùng Masan", "0302017440", "DL", "Đại lý", "KH-DL", "Đại lý / Nhà phân phối", "23 Lê Duẩn, Quận 1, TP.HCM", "79", "Thành phố Hồ Chí Minh", "legal@msc.masangroup.com", "02862555660", "Trương Công Thắng", "Tổng Giám đốc", "TCB", "Techcombank", "1903344556677"),
            BuildCust("KH-ACB", "Ngân hàng TMCP Á Châu (ACB)", "0301452923", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "442 Nguyễn Thị Minh Khai, Quận 3, TP.HCM", "79", "Thành phố Hồ Chí Minh", "vanhanh@acb.com.vn", "02839290999", "Từ Tiến Phát", "Tổng Giám đốc", "ACB", "ACB", "4420001122334"),
            BuildCust("KH-BAOVIET", "Tập đoàn Bảo Việt", "0100111761", "DN", "Doanh nghiệp", "KH-DN", "Khách hàng Doanh nghiệp", "72 Trần Hưng Đạo, Hoàn Kiếm, Hà Nội", "01", "Thành phố Hà Nội", "taichinh@baoviet.com.vn", "02439289999", "Nguyễn Đình An", "Phó Tổng Giám đốc", "BIDV", "BIDV", "2111000445566")
        };

        var existing = (await db.Customers.Select(x => x.CustomerCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = extraCustomers.Where(c => !existing.Contains(c.CustomerCode)).ToList();
        if (toAdd.Count > 0)
        {
            db.Customers.AddRange(toAdd);
            await db.SaveChangesAsync();
        }
    }

    private static Customer BuildCust(
        string code, string name, string mst, string ctype, string ctypeName, string grp, string grpName,
        string address, string provCode, string provName, string email, string phone,
        string repName, string repPos, string bankCode, string bankName, string bankAcc)
        => new()
        {
            NetworkID = "NET01",
            CustomerCodeSys = $"SYS-{code}",
            CustomerCode = code,
            CustomerType = ctype,
            CustomerTypeName = ctypeName,
            CustomerGrpCode = grp,
            CustomerGrpName = grpName,
            CustomerSourceCode = "TRUCTIEP",
            CustomerSourceName = "Kinh doanh trực tiếp",
            CustomerName = name,
            CustomerAddress = address,
            ProvinceCode = provCode,
            ProvinceName = provName,
            CustomerEmail = email,
            ContactEmail = email,
            CustomerPhoneNo = phone,
            CustomerMobilePhone = phone,
            ContactPhone = phone,
            ContactName = repName,
            RepresentName = repName,
            RepresentPosition = repPos,
            TaxCode = mst,
            MST = mst,
            BankCode = bankCode,
            BankName = bankName,
            BankAccountNo = bankAcc,
            InvoiceCustomerName = repName,
            InvoiceOrgName = name,
            InvoiceCustomerAddress = address,
            InvoiceEmailSend = email,
            FlagDealer = ctype == "DL",
            FlagEndUser = true,
            FlagActive = true,
            CreateBy = "seed",
            CreatedAt = DateTime.Now.AddDays(-12)
        };

    private static async Task SeedTempContractsAsync(AppDbContext db)
    {
        var typeMap = await db.ContractTypes.ToDictionaryAsync(t => t.Code ?? "", t => t.Id, StringComparer.OrdinalIgnoreCase);
        var specs = new[]
        {
            ("MHD-NT-001", "NT", "Mẫu Hợp đồng nguyên tắc cung ứng B2B", "Hợp đồng nguyên tắc cung ứng hàng hóa và dịch vụ định kỳ", true, true),
            ("MHD-NDA-001", "NDA", "Mẫu Thỏa thuận bảo mật thông tin (Song ngữ)", "Thỏa thuận bảo mật thông tin kỹ thuật & thương mại (NDA)", false, true),
            ("MHD-TH-001", "TH", "Mẫu Hợp đồng thuê văn phòng & hạ tầng Cloud", "Hợp đồng thuê văn phòng và hạ tầng máy chủ doanh nghiệp", true, false),
            ("MHD-PL-001", "PL", "Mẫu Phụ lục điều chỉnh giá trị & tiến độ", "Phụ lục điều chỉnh phạm vi và giá trị hợp đồng", true, true),
            ("MHD-KT-001", "KT", "Mẫu Hợp đồng kiểm toán báo cáo tài chính", "Hợp đồng dịch vụ kiểm toán BCTC thường niên", true, false),
            ("MHD-LD-001", "LD", "Mẫu Hợp đồng lao động chuyên viên CNTT", "Hợp đồng lao động xác định thời hạn 24 tháng", true, true),
            ("MHD-DV-002", "DV", "Mẫu Hợp đồng triển khai giải pháp eSign Enterprise", "Hợp đồng cung cấp giải pháp ký số doanh nghiệp", true, true),
            ("MHD-MB-002", "MB", "Mẫu Hợp đồng mua bán thiết bị HSM & USB Token", "Hợp đồng mua bán thiết bị phần cứng ký số", false, true)
        };

        var existingCodes = (await db.TempContracts.Select(x => x.TContractCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;
        foreach (var (tCode, ctCode, tName, cName, orderSign, genAk) in specs)
        {
            if (existingCodes.Contains(tCode)) continue;
            typeMap.TryGetValue(ctCode, out var typeId);
            var tpl = new TempContract
            {
                TContractCode = tCode,
                NetworkID = "NET01",
                OrgCode = "0100112233",
                ContractType = ctCode,
                TypeId = typeId > 0 ? typeId : null,
                TContracName = tName,
                ContractName = cName,
                TContractBody = $"Điều 1. Đối tượng của {cName}.\nĐiều 2. Quyền và nghĩa vụ các bên tham gia ký số.\nĐiều 3. Hiệu lực pháp lý chữ ký điện tử theo Luật Giao dịch điện tử 2023.",
                TContractFileName = $"{tCode}.pdf",
                TContractFilePath = $"/templates/{tCode}.pdf",
                TContractFileVersion = "1.0",
                FlagIsFilePath = true,
                FlagCheckOrderSign = orderSign,
                FlagSysGenAccessKey = genAk,
                Remark = "Mẫu chuẩn hóa QContract Enterprise",
                FlagActive = true,
                CreateBy = "seed",
                CreatedAt = DateTime.Now.AddDays(-8)
            };
            tpl.Parties.AddRange([
                new TempContractParty
                {
                    TContractCode = tCode, PartyCode = "PARTY_A", CustomerCode = "HTC",
                    CustomerName = "Công ty Cổ phần Giải pháp HTC", MST = "0100112233",
                    CustomerEmail = "htc@corp.vn", CustomerPhoneNo = "02439990001",
                    RepresentName = "Nguyễn Hoàng Minh", RepresentPosition = "Tổng Giám đốc", Description = "Bên phát hành"
                },
                new TempContractParty
                {
                    TContractCode = tCode, PartyCode = "PARTY_B1", CustomerCode = "KH-FPTIS",
                    CustomerName = "Đối tác ký kết doanh nghiệp", MST = "0104128565",
                    CustomerEmail = "hopdong@fpt.com.vn", CustomerPhoneNo = "02435626000",
                    RepresentName = "Đại diện theo pháp luật", RepresentPosition = "Giám đốc", Description = "Bên đối tác"
                }
            ]);
            tpl.Users.AddRange([
                new TempContractUser { TContractCode = tCode, PartyCode = "PARTY_A", Idx = 1, UserCodeSign = "admin@vinacore.vn", UserNameSign = "Nguyễn Hoàng Minh", UserEmail = "htc@corp.vn", UserPhone = "0901000001" },
                new TempContractUser { TContractCode = tCode, PartyCode = "PARTY_B1", Idx = 2, UserCodeSign = "partner@corp.vn", UserNameSign = "Đại diện Đối tác", UserEmail = "hopdong@fpt.com.vn", UserPhone = "0902000002" }
            ]);
            tpl.Elements.AddRange([
                new TempContractElement { TContractCode = tCode, ElementId = $"{tCode}-EL1", SignByCode = "PARTY_A", ElementType = "DIGITAL", ElementCode = "SIGN_A", ElementName = "Chữ ký số Bên A", PageIdx = 1, ElementX = 72, ElementY = 630, ElementWidth = 180, ElementHeight = 64 },
                new TempContractElement { TContractCode = tCode, ElementId = $"{tCode}-EL2", SignByCode = "PARTY_B1", ElementType = "DIGITAL", ElementCode = "SIGN_B", ElementName = "Chữ ký số Bên B", PageIdx = 1, ElementX = 340, ElementY = 630, ElementWidth = 180, ElementHeight = 64 },
                new TempContractElement { TContractCode = tCode, ElementId = $"{tCode}-EL3", SignByCode = "PARTY_A", ElementType = "CONTRACTNO", ElementCode = "CONTRACTNO", ElementName = "Số hợp đồng", PageIdx = 1, ElementX = 210, ElementY = 88, ElementWidth = 160, ElementHeight = 26 }
            ]);
            db.TempContracts.Add(tpl);
            added++;
        }
        if (added > 0) await db.SaveChangesAsync();
    }

    private static async Task SeedContractsAsync(AppDbContext db)
    {
        var types = await db.ContractTypes.OrderBy(t => t.Id).ToListAsync();
        if (types.Count == 0) return;

        ContractType FindType(string code) =>
            types.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase)) ?? types[0];

        var existingCodes = (await db.Contracts.Select(c => c.Code).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var specs = new (string Code, string ContractNo, string Title, string TypeCode, decimal Value, ContractStatus Status, int DaysAgo, string PartnerName, string PartnerTax, string PartnerEmail, string RepName, bool SignA, bool SignB, string SignType, string Channel)[]
        {
            ("HD2605-0005", "DV-2026-0005", "Triển khai hệ thống Hợp đồng điện tử QContract cho FPT IS", "DV", 680_000_000m, ContractStatus.Completed, 18, "Công ty TNHH Hệ thống Thông tin FPT", "0104128565", "hopdong@fpt.com.vn", "Nguyễn Thế Phương", true, true, "USBTOKEN", "EMAIL"),
            ("HD2605-0006", "NT-2026-0006", "Hợp đồng nguyên tắc cung ứng thiết bị HSM Viettel-CA", "NT", 1_250_000_000m, ContractStatus.PartiallySigned, 11, "Tổng Công ty Giải pháp Doanh nghiệp Viettel", "0100109106", "b2b@viettel.com.vn", "Phạm Trung Kiên", true, false, "REMOTE", "EMAIL"),
            ("HD2605-0007", "NDA-2026-0007", "Thỏa thuận bảo mật tích hợp API VNPT SmartCA", "NDA", 0m, ContractStatus.Completed, 25, "Tổng Công ty Dịch vụ Viễn thông VNPT-VinaPhone", "0106869738", "dn@vnpt.vn", "Nguyễn Văn Tấn", true, true, "SERVER", "EMAIL"),
            ("HD2605-0008", "MB-2026-0008", "Cung cấp 500 USB Token PKCS#11 cho Tập đoàn Hòa Phát", "MB", 325_000_000m, ContractStatus.Sent, 6, "Công ty Cổ phần Tập đoàn Hòa Phát", "0900189284", "muahang@hoaphat.com.vn", "Nguyễn Việt Thắng", false, false, "USBTOKEN", "EMAIL"),
            ("HD2605-0009", "DL-2026-0009", "Hợp đồng đại lý phân phối chuỗi Thế Giới Di Động", "DL", 920_000_000m, ContractStatus.PartiallySigned, 4, "Công ty Cổ phần Đầu tư Thế Giới Di Động", "0306731335", "contract@thegioididong.com", "Đoàn Văn Hiểu Em", true, false, "REMOTE", "ZALO"),
            ("HD2605-0010", "DV-2026-0010", "Dịch vụ vận hành & SLA eSign 24/7 cho Vinamilk", "DV", 490_000_000m, ContractStatus.Completed, 32, "Công ty Cổ phần Sữa Việt Nam (Vinamilk)", "0300588569", "procurement@vinamilk.com.vn", "Mai Kiều Liên", true, true, "USBTOKEN", "EMAIL"),
            ("HD2605-0011", "PL-2026-0011", "Phụ lục gia hạn gói 50.000 hợp đồng cho PNJ", "PL", 185_000_000m, ContractStatus.Sent, 2, "Công ty Cổ phần Vàng bạc Đá quý Phú Nhuận (PNJ)", "0300521758", "phapche@pnj.com.vn", "Lê Trí Thông", false, false, "SERVER", "SMS"),
            ("HD2605-0012", "TH-2026-0012", "Thuê hạ tầng Cloud Server & DR dự phòng ACB", "TH", 360_000_000m, ContractStatus.Draft, 1, "Ngân hàng TMCP Á Châu (ACB)", "0301452923", "vanhanh@acb.com.vn", "Từ Tiến Phát", false, false, "USBTOKEN", "EMAIL"),
            ("HD2605-0013", "KT-2026-0013", "Kiểm toán an toàn thông tin & ISO 27001 Bảo Việt", "KT", 410_000_000m, ContractStatus.Completed, 40, "Tập đoàn Bảo Việt", "0100111761", "taichinh@baoviet.com.vn", "Nguyễn Đình An", true, true, "USBTOKEN", "EMAIL")
        };

        var newContracts = new List<Contract>();
        foreach (var s in specs)
        {
            if (existingCodes.Contains(s.Code)) continue;
            var t = FindType(s.TypeCode);
            var created = DateTime.Now.AddDays(-s.DaysAgo);
            var c = new Contract
            {
                NetworkID = "NET01",
                Code = s.Code,
                ContractNo = s.ContractNo,
                TContractCode = $"MHD-{t.Code}-001",
                TContracName = $"Mẫu {t.Name}",
                Title = s.Title,
                TypeId = t.Id,
                Body = $"Hợp đồng {s.Title} giữa Công ty Cổ phần Giải pháp HTC và {s.PartnerName}. Giá trị thực hiện: {s.Value:N0} VND.",
                Value = s.Value,
                CurrencyCode = "VND",
                CurrencyName = "Việt Nam Đồng",
                CurrencyRate = 1m,
                ValExchange = s.Value,
                ValPaymented = s.Status == ContractStatus.Completed ? s.Value : (s.Status == ContractStatus.PartiallySigned ? s.Value * 0.3m : 0m),
                ValRemain = s.Status == ContractStatus.Completed ? 0m : (s.Status == ContractStatus.PartiallySigned ? s.Value * 0.7m : s.Value),
                Status = s.Status,
                EffStatus = s.Status == ContractStatus.Completed ? EffStatus.Finished : EffStatus.Processing,
                ContractDate = created.Date,
                EffDateStart = created.Date,
                EffDateEnd = created.Date.AddYears(1),
                ContractFileName = $"{s.Code}.pdf",
                ContractFilePath = $"/Contract/Pdf/{s.Code}",
                ContractFileVersion = "1.0",
                FlagOrgCreate = true,
                FlagCheckOrderSign = true,
                FlagSysGenAccessKey = true,
                FlagCheckOTP = s.SignType == "REMOTE",
                FlagElement = true,
                FlagActive = true,
                ChannelTypeContract = s.Channel,
                ChannelTypeOTP = "EMAIL",
                SignType = s.SignType,
                NNTFullName = "Công ty Cổ phần Giải pháp HTC",
                ContactName = "Phòng Pháp chế HTC",
                UserNameCreate = "Trần Minh Pháp",
                PositionCreate = "Trưởng phòng Pháp chế",
                PhoneNoCreate = "0901000002",
                EMailCreate = "phapche@vinacore.vn",
                CreatedBy = "seed",
                CreatedAt = created,
                SentAt = s.Status >= ContractStatus.Sent ? created.AddHours(3) : null,
                CompletedAt = s.Status == ContractStatus.Completed ? created.AddDays(1) : null,
                FinishedAt = s.Status == ContractStatus.Completed ? created.AddDays(1) : null
            };

            c.Parties.Add(new ContractParty
            {
                PartyCode = "PARTY_A",
                CustomerCode = "HTC",
                Name = "Công ty Cổ phần Giải pháp HTC",
                CustomerName = "Công ty Cổ phần Giải pháp HTC",
                TaxCode = "0100112233",
                Email = "htc@corp.vn",
                Phone = "02439990001",
                Role = PartyRole.PartyA,
                SignOrder = 1,
                HasSigned = s.SignA,
                SignedAt = s.SignA ? created.AddHours(6) : null,
                FlagOrgCreate = true,
                ContractPartyStatus = s.SignA ? "CONFIRMED" : (s.Status >= ContractStatus.Sent ? "ONPROCESS" : "PENDING"),
                UserSignStatus = s.SignA ? "CONFIRMED" : "PENDING",
                RepresentName = "Nguyễn Hoàng Minh",
                RepresentPosition = "Tổng Giám đốc",
                ValContract = s.Value,
                ValExchange = s.Value,
                UserToken = $"TK-{s.Code}-A",
                AccessKey = $"AK{s.Code.Replace("-", "")}A"
            });

            c.Parties.Add(new ContractParty
            {
                PartyCode = "PARTY_B1",
                CustomerCode = $"KH-{s.Code}",
                Name = s.PartnerName,
                CustomerName = s.PartnerName,
                TaxCode = s.PartnerTax,
                Email = s.PartnerEmail,
                Phone = "02838001122",
                Role = PartyRole.PartyB,
                SignOrder = 2,
                HasSigned = s.SignB,
                SignedAt = s.SignB ? created.AddDays(1) : null,
                FlagOrgCreate = false,
                ContractPartyStatus = s.SignB ? "CONFIRMED" : (s.Status >= ContractStatus.Sent ? "ONPROCESS" : "PENDING"),
                UserSignStatus = s.SignB ? "CONFIRMED" : "PENDING",
                RepresentName = s.RepName,
                RepresentPosition = "Tổng Giám đốc",
                ValContract = s.Value,
                ValExchange = s.Value,
                UserToken = $"TK-{s.Code}-B",
                AccessKey = $"AK{s.Code.Replace("-", "")}B"
            });

            c.Elements.Add(new ContractElement
            {
                ElementId = $"EL-{s.Code}-1", PartyCode = "PARTY_A", ElementType = "DIGITAL",
                ElementCode = "SIGN_A", ElementName = "Chữ ký số Bên A (HTC)", PageIdx = 1,
                ElementX = 70, ElementY = 635, ElementWidth = 180, ElementHeight = 64,
                ElementSignStatus = s.SignA ? "CONFIRMED" : "PENDING",
                TimeOfSigning = s.SignA ? created.AddHours(6) : null,
                ConfirmBy = s.SignA ? "Nguyễn Hoàng Minh" : null,
                SignTypeCTS = s.SignA ? s.SignType : null,
                SerialNumberCA = s.SignA ? $"5401-CA-{s.Code}-A" : null,
                SigningReason = s.SignA ? "Phê duyệt và phát hành hợp đồng" : null
            });
            c.Elements.Add(new ContractElement
            {
                ElementId = $"EL-{s.Code}-2", PartyCode = "PARTY_B1", ElementType = "DIGITAL",
                ElementCode = "SIGN_B", ElementName = $"Chữ ký số Bên B ({s.RepName})", PageIdx = 1,
                ElementX = 330, ElementY = 635, ElementWidth = 180, ElementHeight = 64,
                ElementSignStatus = s.SignB ? "CONFIRMED" : "PENDING",
                TimeOfSigning = s.SignB ? created.AddDays(1) : null,
                ConfirmBy = s.SignB ? s.RepName : null,
                SignTypeCTS = s.SignB ? s.SignType : null,
                SerialNumberCA = s.SignB ? $"5402-CA-{s.Code}-B" : null,
                SigningReason = s.SignB ? "Xác nhận đồng ý toàn bộ điều khoản" : null
            });

            c.Files.Add(new ContractFile
            {
                Idx = 1,
                ContractFileName = $"{s.Code}.pdf",
                ContractFilePath = $"/Contract/Pdf/{s.Code}",
                ContractFileDesc = $"Bản chính PDF {s.Title}",
                RefDocType = "MAIN",
                FlagPublic = true,
                FlagActive = true
            });

            newContracts.Add(c);
        }

        if (newContracts.Count > 0)
        {
            db.Contracts.AddRange(newContracts);
            await db.SaveChangesAsync();

            foreach (var c in newContracts)
            {
                db.ContractCheckers.Add(new ContractChecker
                {
                    ContractId = c.Id,
                    ContractCode = c.Code,
                    UserCode = "phapche@vinacore.vn",
                    Idx = 1,
                    UserName = "Trần Minh Pháp",
                    Email = "phapche@vinacore.vn",
                    Position = "Trưởng phòng Pháp chế",
                    FlagChecker = true,
                    FlagCheck = c.Status >= ContractStatus.Sent,
                    FlagSeq = true,
                    CheckDTimeUTC = c.Status >= ContractStatus.Sent ? c.CreatedAt.AddHours(1) : null
                });

                if (c.Status >= ContractStatus.Sent)
                {
                    var pB = c.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB);
                    if (pB != null)
                    {
                        db.ContractSendHists.Add(new ContractSendHist
                        {
                            ContractId = c.Id,
                            ContractCode = c.Code,
                            PartyCode = pB.PartyCode ?? "PARTY_B1",
                            UserToken = pB.UserToken ?? $"TK-{c.Code}-B",
                            UserName = pB.Name,
                            DTimeSend = c.SentAt ?? c.CreatedAt.AddHours(3),
                            ChannelType = c.ChannelTypeContract ?? "EMAIL",
                            BulletinType = "CONTRACT",
                            InfoReceive = pB.Email ?? "partner@corp.vn",
                            PartyName = pB.CustomerName ?? pB.Name,
                            Remark = $"Gửi thông báo ký hợp đồng qua {c.ChannelTypeContract ?? "EMAIL"}"
                        });
                    }
                }
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedDocumentAssetsAsync(AppDbContext db)
    {
        var existing = (await db.ContractDocumentAssets.Select(x => x.AssetCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var items = new[]
        {
            new ContractDocumentAsset { AssetCode = "DOC-2026-0001", FolderPath = "/HopDong", FileName = "HD2605-0005_FPTIS.pdf", FileUrl = "/Contract/Pdf/1", MimeType = "application/pdf", SizeBytes = 428_512, RefContractCode = "HD2605-0005", RefType = "CONTRACT", Description = "Hợp đồng triển khai QContract cho FPT IS (đã ký số 2 bên)", CreateBy = "admin@vinacore.vn" },
            new ContractDocumentAsset { AssetCode = "DOC-2026-0002", FolderPath = "/HopDong", FileName = "HD2605-0006_Viettel.pdf", FileUrl = "/Contract/Pdf/2", MimeType = "application/pdf", SizeBytes = 512_900, RefContractCode = "HD2605-0006", RefType = "CONTRACT", Description = "Hợp đồng nguyên tắc cung ứng thiết bị HSM Viettel-CA", CreateBy = "phapche@vinacore.vn" },
            new ContractDocumentAsset { AssetCode = "DOC-2026-0003", FolderPath = "/MauHopDong", FileName = "MHD-MB-001_Chuan.pdf", FileUrl = "/templates/Mau-Hop-Dong-Mua-Ban.pdf", MimeType = "application/pdf", SizeBytes = 285_400, RefContractCode = "MHD-MB-001", RefType = "TEMPLATE", Description = "Mẫu hợp đồng mua bán hàng hóa chuẩn 2026", CreateBy = "seed" },
            new ContractDocumentAsset { AssetCode = "DOC-2026-0004", FolderPath = "/MauHopDong", FileName = "MHD-NDA-001_SongNgu.pdf", FileUrl = "/templates/MHD-NDA-001.pdf", MimeType = "application/pdf", SizeBytes = 198_240, RefContractCode = "MHD-NDA-001", RefType = "TEMPLATE", Description = "Mẫu thỏa thuận bảo mật thông tin NDA song ngữ Việt-Anh", CreateBy = "seed" },
            new ContractDocumentAsset { AssetCode = "DOC-2026-0005", FolderPath = "/PhuLuc", FileName = "PhuLuc_GiaHan_PNJ_2026.pdf", FileUrl = "/templates/MHD-PL-001.pdf", MimeType = "application/pdf", SizeBytes = 164_880, RefContractCode = "HD2605-0011", RefType = "ANNEX", Description = "Phụ lục gia hạn gói 50.000 hợp đồng cho PNJ", CreateBy = "kinhdoanh@vinacore.vn" },
            new ContractDocumentAsset { AssetCode = "DOC-2026-0006", FolderPath = "/ChungThuSo", FileName = "VNPT-CA_HTC_2025_2028.cer", FileUrl = "/certs/htc-vnpt-ca.cer", MimeType = "application/pkix-cert", SizeBytes = 4_096, RefContractCode = "0100112233", RefType = "CERT", Description = "Chứng thư số công cộng VNPT-CA của Công ty HTC", CreateBy = "admin@vinacore.vn" }
        };

        var toAdd = items.Where(x => !existing.Contains(x.AssetCode)).ToList();
        if (toAdd.Count > 0)
        {
            db.ContractDocumentAssets.AddRange(toAdd);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedESignJobsAndDiagnosticsAsync(AppDbContext db)
    {
        var existingJobs = (await db.ESignProcessingJobs.Select(x => x.JobCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var jobs = new[]
        {
            new ESignProcessingJob { JobCode = "JOB-ESIGN-001", ContractCode = "HD2605-0005", FileName = "HD2605-0005_FPTIS.pdf", SignType = "USBTOKEN", ProgressPercent = 100, PercentageLabel = "100% — Đã ký số & đóng dấu thời gian TSA", Status = "Completed", CertSubject = "CN=CÔNG TY CỔ PHẦN GIẢI PHÁP HTC", SerialNumberCA = "5401-0001-9988-7766", ResultMessage = "Ký số hợp lệ hai bên, hash SHA-256 khớp", StartedAt = DateTime.Now.AddDays(-2), CompletedAt = DateTime.Now.AddDays(-2).AddSeconds(4) },
            new ESignProcessingJob { JobCode = "JOB-ESIGN-002", ContractCode = "HD2605-0006", FileName = "HD2605-0006_Viettel.pdf", SignType = "REMOTE", ProgressPercent = 65, PercentageLabel = "65% — Đang chờ đối tác xác nhận Remote CA", Status = "Running", CertSubject = "CN=CÔNG TY CỔ PHẦN GIẢI PHÁP HTC", SerialNumberCA = "SRV-9900-1122", ResultMessage = "Bên A đã ký HSM, đang chờ Bên B xác thực VNPT SmartCA", StartedAt = DateTime.Now.AddHours(-3) },
            new ESignProcessingJob { JobCode = "JOB-ESIGN-003", ContractCode = "HD2605-0010", FileName = "HD2605-0010_Vinamilk.pdf", SignType = "SERVER", ProgressPercent = 100, PercentageLabel = "100% — Hoàn tất ký Server HSM", Status = "Completed", CertSubject = "CN=CÔNG TY CỔ PHẦN GIẢI PHÁP HTC", SerialNumberCA = "SRV-9900-1122", ResultMessage = "Chứng thư Server HSM ký tự động thành công", StartedAt = DateTime.Now.AddDays(-5), CompletedAt = DateTime.Now.AddDays(-5).AddSeconds(2) }
        };

        var addJobs = jobs.Where(x => !existingJobs.Contains(x.JobCode)).ToList();
        if (addJobs.Count > 0)
        {
            db.ESignProcessingJobs.AddRange(addJobs);
            await db.SaveChangesAsync();
        }

        var existingLogs = (await db.ESignDiagnosticLogs.Select(x => x.TestCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var logs = new[]
        {
            new ESignDiagnosticLog { TestCode = "TST-CA-001", TestMode = "DIGITAL", ContractCode = "HD2605-0005", CertSubjectCN = "Công ty Cổ phần Giải pháp HTC", CertTaxCode = "0100112233", SerialNumber = "5401-0001-9988-7766", IssuerCN = "VNPT-CA", LatencyMs = 142, Success = true, Message = "Khởi tạo USB Token PKCS#11 thành công, chứng thư còn hạn tới 2028", ExecutedBy = "admin@vinacore.vn", ExecutedAt = DateTime.Now.AddDays(-1) },
            new ESignDiagnosticLog { TestCode = "TST-CA-002", TestMode = "SERVER_HSM", ContractCode = "HD2605-0007", CertSubjectCN = "Công ty Cổ phần Giải pháp HTC", CertTaxCode = "0100112233", SerialNumber = "SRV-9900-1122", IssuerCN = "Viettel-CA HSM", LatencyMs = 88, Success = true, Message = "Ký thử Server HSM PFX thành công, timestamp TSA hợp lệ", ExecutedBy = "phapche@vinacore.vn", ExecutedAt = DateTime.Now.AddHours(-6) },
            new ESignDiagnosticLog { TestCode = "TST-CA-003", TestMode = "REMOTE_CA", ContractCode = "HD2605-0006", CertSubjectCN = "Chi nhánh HTC Miền Nam", CertTaxCode = "0100112233-001", SerialNumber = "RMT-7788-4455", IssuerCN = "VNPT-SMARTCA", LatencyMs = 315, Success = true, Message = "Kết nối VNPT SmartCA Agreement UUID agr-hcm-9988-7766 sẵn sàng", ExecutedBy = "kinhdoanh@vinacore.vn", ExecutedAt = DateTime.Now.AddHours(-2) }
        };

        var addLogs = logs.Where(x => !existingLogs.Contains(x.TestCode)).ToList();
        if (addLogs.Count > 0)
        {
            db.ESignDiagnosticLogs.AddRange(addLogs);
            await db.SaveChangesAsync();
        }
    }
}
