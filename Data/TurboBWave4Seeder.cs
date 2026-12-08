using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho 12 màn Turbo-B Wave 4 (SQLite + PostgreSQL).
/// Khắc phục bẫy #28: EnsureCreated() bỏ qua khi DB đã tồn tại từ Wave trước.
/// </summary>
public static class TurboBWave4Seeder
{
    public static async Task MigrateAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateAsync(db);
        var now = DateTime.UtcNow;

        // 1. CustomerDynamicFields (Mst_Customer/AdditionalInformation & Modals)
        if (!await db.CustomerDynamicFields.AnyAsync())
        {
            db.CustomerDynamicFields.AddRange(
                new CustomerDynamicField
                {
                    OrgID = "ORG01",
                    NetworkID = "NET01",
                    Code = "NGANH_NGHE",
                    Title = "Ngành nghề kinh doanh",
                    ControlType = 1,
                    DataType = 1,
                    DefaultValue = "Công nghệ thông tin",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new CustomerDynamicField
                {
                    OrgID = "ORG01",
                    NetworkID = "NET01",
                    Code = "QUY_MO_NHAN_SU",
                    Title = "Quy mô nhân sự",
                    ControlType = 1,
                    DataType = 2,
                    DefaultValue = "50",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new CustomerDynamicField
                {
                    OrgID = "ORG01",
                    NetworkID = "NET01",
                    Code = "NGAY_KY_HOP_TAC",
                    Title = "Ngày ký hợp tác đầu tiên",
                    ControlType = 1,
                    DataType = 6,
                    DefaultValue = now.ToString("yyyy-MM-dd"),
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 2. CustomerExtendedInfos cho các Customers đã seed
        var customers = await db.Customers.OrderBy(x => x.Id).ToListAsync();
        if (customers.Count > 0 && !await db.CustomerExtendedInfos.AnyAsync())
        {
            foreach (var c in customers.Take(3))
            {
                db.CustomerExtendedInfos.Add(new CustomerExtendedInfo
                {
                    CustomerId = c.Id,
                    CustomerCodeSys = c.CustomerCodeSys,
                    OrgID = "ORG01",
                    CustomerSourceNameActual = c.CustomerSourceName ?? "Website",
                    CustomerAvatarName = "avatar-default.png",
                    CustomerAvatarSpec = "image/png",
                    FlagCustomerAvatarPath = true,
                    CustomerAvatarPath = "",
                    ListOfCustDynamicFieldValue = "{\"NGANH_NGHE\":\"Thương mại & Dịch vụ\",\"QUY_MO_NHAN_SU\":\"120\"}",
                    Network_NNTFullName = "Công ty Cổ phần Công nghệ QContract",
                    GLN = "89300000000" + c.Id,
                    CodeGuid = $"CUST-{c.CustomerCodeSys}",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }

        // 3. PrdBoms (Mst_Product/GetBOM)
        if (!await db.PrdBoms.AnyAsync())
        {
            var products = await db.Products.Where(x => x.ProductLevelSys == "ROOTPRD").OrderBy(x => x.Id).ToListAsync();
            if (products.Count >= 2)
            {
                var parent = products.FirstOrDefault(p => p.ProductType == "COMBO") ?? products[0];
                foreach (var child in products.Where(p => p.ProductCode != parent.ProductCode).Take(2))
                {
                    db.PrdBoms.Add(new PrdBom
                    {
                        OrgID = "ORG01",
                        ProductCode = child.ProductCode,
                        NetworkID = "NET01",
                        OrgIDParent = "ORG01",
                        ProductCodeParent = parent.ProductCode,
                        Qty = 1m,
                        FlagActive = true,
                        LogLUDTimeUTC = now,
                        LogLUBy = "seed",
                        mp_ProductCode = child.ProductCode,
                        mp_ProductName = child.ProductName,
                        mp_UPBuy = child.UPBuy,
                        mp_UPSell = child.UPSell,
                        mp_ProductCodeUser = child.ProductCodeUser
                    });
                }
                await db.SaveChangesAsync();
            }
        }

        // 4. EmailContentDispatchLogs (GuiDoiTac, GuiOTP, KetThucHD)
        if (!await db.EmailContentDispatchLogs.AnyAsync())
        {
            var contract = await db.Contracts.OrderBy(x => x.Id).FirstOrDefaultAsync();
            var cCode = contract?.Code ?? "HD-2026-0001";
            var cNo = contract?.ContractNo ?? "MB-2026-0001";
            db.EmailContentDispatchLogs.AddRange(
                new EmailContentDispatchLog
                {
                    TemplateType = "GuiDoiTac",
                    ContractCode = cCode,
                    ContractNo = cNo,
                    CustomerName = "Công ty TNHH Đối Tác Mẫu",
                    RecipientEmail = "doitac@example.com",
                    Subject = "HƯỚNG DẪN NHẬN HỢP ĐỒNG ĐIỆN TỬ",
                    LinkUrl = $"/ESign/CustomerSign?contractCode={cCode}",
                    NNTFullName = contract?.NNTFullName ?? "Công ty Cổ phần QContract",
                    UserNameCreate = contract?.UserNameCreate ?? "Admin QContract",
                    PhoneNoCreate = contract?.PhoneNoCreate ?? "024.7300.9999",
                    EMailCreate = contract?.EMailCreate ?? "support@qcontract.vn",
                    RenderedHtml = $"<p>Kính gửi Quý Công ty TNHH Đối Tác Mẫu, Số hợp đồng: {cNo}</p>",
                    DispatchStatus = "PREVIEW",
                    CreateBy = "seed",
                    CreatedAt = now
                },
                new EmailContentDispatchLog
                {
                    TemplateType = "GuiOTP",
                    ContractCode = cCode,
                    ContractNo = cNo,
                    CustomerName = "Công ty TNHH Đối Tác Mẫu",
                    RecipientEmail = "doitac@example.com",
                    Subject = "MÃ XÁC THỰC OTP",
                    OtpCode = "482910",
                    NNTFullName = contract?.NNTFullName ?? "Công ty Cổ phần QContract",
                    UserNameCreate = contract?.UserNameCreate ?? "Admin QContract",
                    PhoneNoCreate = contract?.PhoneNoCreate ?? "024.7300.9999",
                    EMailCreate = contract?.EMailCreate ?? "support@qcontract.vn",
                    RenderedHtml = "<p>Mã xác thực OTP của bạn là: 482910</p>",
                    DispatchStatus = "PREVIEW",
                    CreateBy = "seed",
                    CreatedAt = now
                },
                new EmailContentDispatchLog
                {
                    TemplateType = "KetThucHD",
                    ContractCode = cCode,
                    ContractNo = cNo,
                    CustomerName = "Công ty TNHH Đối Tác Mẫu",
                    RecipientEmail = "doitac@example.com",
                    Subject = "THÔNG BÁO KẾT THÚC HỢP ĐỒNG ĐIỆN TỬ",
                    LinkUrl = $"/ESign/CustomerSign?contractCode={cCode}",
                    FinishCustomerName = "Công ty Cổ phần QContract",
                    NNTFullName = contract?.NNTFullName ?? "Công ty Cổ phần QContract",
                    UserNameCreate = contract?.UserNameCreate ?? "Admin QContract",
                    PhoneNoCreate = contract?.PhoneNoCreate ?? "024.7300.9999",
                    EMailCreate = contract?.EMailCreate ?? "support@qcontract.vn",
                    RenderedHtml = $"<p>Hợp đồng {cNo} đã được đề nghị kết thúc/chấm dứt.</p>",
                    DispatchStatus = "PREVIEW",
                    CreateBy = "seed",
                    CreatedAt = now
                }
            );
            await db.SaveChangesAsync();
        }

        // 5. ESignNotificationRecords (ESign/Notification)
        if (!await db.ESignNotificationRecords.AnyAsync())
        {
            db.ESignNotificationRecords.AddRange(
                new ESignNotificationRecord
                {
                    ContractCode = "HD-2026-0001",
                    PartyCode = "PARTY_B",
                    MessageCode = "error-signer-not-valid",
                    MessageText = "Không tìm thấy thông tin đối tác ký",
                    SubMessageText = "Vui lòng kiểm tra lại liên kết ký hoặc liên hệ đơn vị phát hành hợp đồng.",
                    Severity = "error",
                    IsResolved = false,
                    CreateBy = "seed",
                    CreatedAt = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ESignNotificationRecord
                {
                    ContractCode = "HD-2026-0001",
                    PartyCode = "PARTY_B",
                    MessageCode = "session-expired",
                    MessageText = "Phiên ký đã hết hạn",
                    SubMessageText = "Vui lòng yêu cầu cấp lại liên kết ký điện tử mới.",
                    Severity = "warning",
                    IsResolved = false,
                    CreateBy = "seed",
                    CreatedAt = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 6. HomeContactInquiries (Home/Contact)
        if (!await db.HomeContactInquiries.AnyAsync())
        {
            db.HomeContactInquiries.Add(new HomeContactInquiry
            {
                FullName = "Nguyễn Văn Hỗ Trợ",
                Email = "support@qcontract.vn",
                Phone = "02473009999",
                Subject = "Hỗ trợ triển khai hợp đồng điện tử",
                Message = "Kênh tiếp nhận yêu cầu hỗ trợ kỹ thuật và tư vấn hợp đồng điện tử Q-Contract.",
                InquiryStatus = "NEW",
                CreateBy = "seed",
                CreatedAt = now
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync();

        var ddls = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "CustomerDynamicFields" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerDynamicFields" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "NetworkID" TEXT NULL,
                "Code" TEXT NOT NULL DEFAULT '',
                "Title" TEXT NOT NULL DEFAULT '',
                "ControlType" INTEGER NOT NULL DEFAULT 1,
                "DataType" INTEGER NOT NULL DEFAULT 1,
                "DefaultValue" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CustomerDynamicFields_OrgId_Code" ON "CustomerDynamicFields" ("OrgId", "Code");
            """,
            """
            CREATE TABLE IF NOT EXISTS "CustomerExtendedInfos" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerExtendedInfos" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "CustomerId" INTEGER NOT NULL,
                "CustomerCodeSys" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "CustomerSourceNameActual" TEXT NULL,
                "CustomerAvatarName" TEXT NULL,
                "CustomerAvatarSpec" TEXT NULL,
                "FlagCustomerAvatarPath" INTEGER NOT NULL DEFAULT 0,
                "CustomerAvatarPath" TEXT NULL,
                "GovIDCardDate" TEXT NULL,
                "GovIDCardPlace" TEXT NULL,
                "ListOfCustDynamicFieldValue" TEXT NULL,
                "GLN" TEXT NULL,
                "Coordinates" TEXT NULL,
                "Network_NNTFullName" TEXT NULL,
                "SolutionCode" TEXT NULL,
                "FunctionActionType" TEXT NULL,
                "CodeGuid" TEXT NULL,
                "DTimeUsed" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CustomerExtendedInfos_OrgId_CustomerCodeSys" ON "CustomerExtendedInfos" ("OrgId", "CustomerCodeSys");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_CustomerExtendedInfos_OrgId_CustomerId" ON "CustomerExtendedInfos" ("OrgId", "CustomerId");
            """,
            """
            CREATE TABLE IF NOT EXISTS "PrdBoms" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PrdBoms" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "OrgIDParent" TEXT NULL,
                "ProductCodeParent" TEXT NOT NULL DEFAULT '',
                "Qty" TEXT NOT NULL DEFAULT '1',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                "mp_ProductCode" TEXT NULL,
                "mp_ProductName" TEXT NULL,
                "mp_UPBuy" TEXT NOT NULL DEFAULT '0',
                "mp_UPSell" TEXT NOT NULL DEFAULT '0',
                "mp_ProductCodeUser" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_PrdBoms_OrgId_ProductCodeParent_ProductCode" ON "PrdBoms" ("OrgId", "ProductCodeParent", "ProductCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "EmailContentDispatchLogs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_EmailContentDispatchLogs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TemplateType" TEXT NOT NULL DEFAULT 'GuiDoiTac',
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "ContractNo" TEXT NULL,
                "CustomerName" TEXT NULL,
                "RecipientEmail" TEXT NULL,
                "Subject" TEXT NULL,
                "LinkUrl" TEXT NULL,
                "OtpCode" TEXT NULL,
                "FinishCustomerName" TEXT NULL,
                "NNTFullName" TEXT NULL,
                "UserNameCreate" TEXT NULL,
                "PhoneNoCreate" TEXT NULL,
                "EMailCreate" TEXT NULL,
                "RenderedHtml" TEXT NOT NULL DEFAULT '',
                "DispatchStatus" TEXT NOT NULL DEFAULT 'PREVIEW',
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_EmailContentDispatchLogs_OrgId_TemplateType_CreatedAt" ON "EmailContentDispatchLogs" ("OrgId", "TemplateType", "CreatedAt");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ESignNotificationRecords" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ESignNotificationRecords" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractCode" TEXT NULL,
                "PartyCode" TEXT NULL,
                "UserToken" TEXT NULL,
                "MessageCode" TEXT NOT NULL DEFAULT 'session-expired',
                "MessageText" TEXT NOT NULL DEFAULT '',
                "SubMessageText" TEXT NULL,
                "Severity" TEXT NOT NULL DEFAULT 'warning',
                "IsResolved" INTEGER NOT NULL DEFAULT 0,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_ESignNotificationRecords_OrgId_MessageCode_CreatedAt" ON "ESignNotificationRecords" ("OrgId", "MessageCode", "CreatedAt");
            """,
            """
            CREATE TABLE IF NOT EXISTS "HomeContactInquiries" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_HomeContactInquiries" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "FullName" TEXT NOT NULL DEFAULT '',
                "Email" TEXT NOT NULL DEFAULT '',
                "Phone" TEXT NULL,
                "Subject" TEXT NOT NULL DEFAULT '',
                "Message" TEXT NOT NULL DEFAULT '',
                "InquiryStatus" TEXT NOT NULL DEFAULT 'NEW',
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_HomeContactInquiries_OrgId_CreatedAt" ON "HomeContactInquiries" ("OrgId", "CreatedAt");
            """
        };

        foreach (var ddl in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerDynamicFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"NetworkID\" text NULL, \"Code\" text NOT NULL DEFAULT '', \"Title\" text NOT NULL DEFAULT '', \"ControlType\" integer NOT NULL DEFAULT 1, \"DataType\" integer NOT NULL DEFAULT 1, \"DefaultValue\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerDynamicFields_OrgId_Code\" ON minicontract.\"CustomerDynamicFields\" (\"OrgId\", \"Code\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerExtendedInfos\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerId\" integer NOT NULL, \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"CustomerSourceNameActual\" text NULL, \"CustomerAvatarName\" text NULL, \"CustomerAvatarSpec\" text NULL, \"FlagCustomerAvatarPath\" boolean NOT NULL DEFAULT false, \"CustomerAvatarPath\" text NULL, \"GovIDCardDate\" text NULL, \"GovIDCardPlace\" text NULL, \"ListOfCustDynamicFieldValue\" text NULL, \"GLN\" text NULL, \"Coordinates\" text NULL, \"Network_NNTFullName\" text NULL, \"SolutionCode\" text NULL, \"FunctionActionType\" text NULL, \"CodeGuid\" text NULL, \"DTimeUsed\" timestamp NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerExtendedInfos_OrgId_CustomerCodeSys\" ON minicontract.\"CustomerExtendedInfos\" (\"OrgId\", \"CustomerCodeSys\")",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerExtendedInfos_OrgId_CustomerId\" ON minicontract.\"CustomerExtendedInfos\" (\"OrgId\", \"CustomerId\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"PrdBoms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"OrgIDParent\" text NULL, \"ProductCodeParent\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,4) NOT NULL DEFAULT 1, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL, \"mp_ProductCode\" text NULL, \"mp_ProductName\" text NULL, \"mp_UPBuy\" numeric(18,2) NOT NULL DEFAULT 0, \"mp_UPSell\" numeric(18,2) NOT NULL DEFAULT 0, \"mp_ProductCodeUser\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_PrdBoms_OrgId_ProductCodeParent_ProductCode\" ON minicontract.\"PrdBoms\" (\"OrgId\", \"ProductCodeParent\", \"ProductCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"EmailContentDispatchLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TemplateType\" text NOT NULL DEFAULT 'GuiDoiTac', \"ContractCode\" text NOT NULL DEFAULT '', \"ContractNo\" text NULL, \"CustomerName\" text NULL, \"RecipientEmail\" text NULL, \"Subject\" text NULL, \"LinkUrl\" text NULL, \"OtpCode\" text NULL, \"FinishCustomerName\" text NULL, \"NNTFullName\" text NULL, \"UserNameCreate\" text NULL, \"PhoneNoCreate\" text NULL, \"EMailCreate\" text NULL, \"RenderedHtml\" text NOT NULL DEFAULT '', \"DispatchStatus\" text NOT NULL DEFAULT 'PREVIEW', \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_EmailContentDispatchLogs_OrgId_TemplateType_CreatedAt\" ON minicontract.\"EmailContentDispatchLogs\" (\"OrgId\", \"TemplateType\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ESignNotificationRecords\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractCode\" text NULL, \"PartyCode\" text NULL, \"UserToken\" text NULL, \"MessageCode\" text NOT NULL DEFAULT 'session-expired', \"MessageText\" text NOT NULL DEFAULT '', \"SubMessageText\" text NULL, \"Severity\" text NOT NULL DEFAULT 'warning', \"IsResolved\" boolean NOT NULL DEFAULT false, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_ESignNotificationRecords_OrgId_MessageCode_CreatedAt\" ON minicontract.\"ESignNotificationRecords\" (\"OrgId\", \"MessageCode\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"HomeContactInquiries\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"FullName\" text NOT NULL DEFAULT '', \"Email\" text NOT NULL DEFAULT '', \"Phone\" text NULL, \"Subject\" text NOT NULL DEFAULT '', \"Message\" text NOT NULL DEFAULT '', \"InquiryStatus\" text NOT NULL DEFAULT 'NEW', \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_HomeContactInquiries_OrgId_CreatedAt\" ON minicontract.\"HomeContactInquiries\" (\"OrgId\", \"CreatedAt\")"
        };
        var tables = new[]
        {
            "CustomerDynamicFields", "CustomerExtendedInfos", "PrdBoms",
            "EmailContentDispatchLogs", "ESignNotificationRecords", "HomeContactInquiries"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("W4 DDL: " + ex.Message); }
    }
}
