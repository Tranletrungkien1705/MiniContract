using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho 12 màn Turbo-B Wave 3 (SQLite + PostgreSQL).
/// Khắc phục bẫy #28: EnsureCreated() bỏ qua khi DB đã tồn tại từ Wave trước.
/// </summary>
public static class TurboBWave3Seeder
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

        // 1. InvoiceLicense (DashboardLicense & DashboardSummary)
        if (!await db.InvoiceLicenses.AnyAsync())
        {
            var contracts = await db.Contracts.AsNoTracking().ToListAsync();
            decimal used = contracts.Count(c => c.Status != ContractStatus.Draft);
            decimal cancelled = contracts.Count(c => c.Status == ContractStatus.Cancelled);
            decimal issued = 500m;
            db.InvoiceLicenses.Add(new InvoiceLicense
            {
                MST = "0100112233",
                NetworkID = "NET01",
                PackageId = "QCONTRACT_PRO_1000",
                TotalQty = 1000m,
                TotalQtyIssued = issued,
                TotalQtyUsed = used,
                TotalQtyCancel = cancelled,
                Qty = issued,
                QtyRemain = Math.Max(0m, issued - used),
                StartDate = new DateTime(now.Year, 1, 1),
                EndDate = new DateTime(now.Year + 1, 12, 31),
                LicStatus = "ACTIVE",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        // 2. NotificationSettingRecord + Items (Notification/Setting)
        if (!await db.NotificationSettings.AnyAsync())
        {
            var setting = new NotificationSettingRecord
            {
                UserId = 1001,
                UserCode = "admin@vinacore.vn",
                NetworkId = "NET01",
                Sound = true,
                Popup = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed",
                Items =
                [
                    new NotificationSettingItemRecord
                    {
                        UserCode = "admin@vinacore.vn",
                        SolutionCode = "QCONTRACT",
                        SolutionName = "Quản lý hợp đồng điện tử",
                        TypeCode = "CONTRACT",
                        Description = "Thông báo tạo mới, trình ký, hoàn tất hợp đồng",
                        Enable = true,
                        LogLUDTimeUTC = now,
                        LogLUBy = "seed"
                    },
                    new NotificationSettingItemRecord
                    {
                        UserCode = "admin@vinacore.vn",
                        SolutionCode = "ESIGN",
                        SolutionName = "Ký số & Xác thực OTP",
                        TypeCode = "SIGN",
                        Description = "Thông báo trạng thái ký điện tử từ đối tác",
                        Enable = true,
                        LogLUDTimeUTC = now,
                        LogLUBy = "seed"
                    },
                    new NotificationSettingItemRecord
                    {
                        UserCode = "admin@vinacore.vn",
                        SolutionCode = "System",
                        SolutionName = "Cảnh báo hệ thống & License",
                        TypeCode = "SYSTEM",
                        Description = "Thông báo gia hạn chữ ký số, hạn mức license",
                        Enable = true,
                        LogLUDTimeUTC = now,
                        LogLUBy = "seed"
                    }
                ]
            };
            db.NotificationSettings.Add(setting);
            await db.SaveChangesAsync();
        }

        // 3. OrdOrderPO (Mst_Product/BindDataOrd_Ord_OrderPO)
        if (!await db.OrdOrderPOs.AnyAsync())
        {
            db.OrdOrderPOs.AddRange(
                new OrdOrderPO
                {
                    OrderPONo = "PO-2026-0001",
                    AreaCode = "KV-MB",
                    AreaName = "Miền Bắc",
                    DealerCode = "DL-HN-01",
                    mdls_DealerSubName = "Đại lý Công nghệ Hà Nội",
                    CustomerCode = "KH-001",
                    ProductCode = "SP-HD-01",
                    ProductName = "Gói hợp đồng điện tử 500",
                    TotalValOrdActual = 50_000_000m,
                    TotalValDiscountActual = 2_500_000m,
                    TotalPriceAfterDiscount = 47_500_000m,
                    TotalValPaid = 20_000_000m,
                    TotalValRemain = 27_500_000m,
                    OrdStatus = "PENDING",
                    OrderDate = now.AddDays(-2),
                    Remark = "Đơn đặt hàng bổ sung quý II",
                    CreateBy = "seed",
                    CreatedAt = now.AddDays(-2)
                },
                new OrdOrderPO
                {
                    OrderPONo = "PO-2026-0002",
                    AreaCode = "KV-MN",
                    AreaName = "Miền Nam",
                    DealerCode = "DL-HCM-02",
                    mdls_DealerSubName = "Đại lý Giải pháp Sài Gòn",
                    CustomerCode = "KH-002",
                    ProductCode = "SP-CKS-01",
                    ProductName = "Thiết bị USB Token CKS",
                    TotalValOrdActual = 30_000_000m,
                    TotalValDiscountActual = 1_500_000m,
                    TotalPriceAfterDiscount = 28_500_000m,
                    TotalValPaid = 28_500_000m,
                    TotalValRemain = 0m,
                    OrdStatus = "APPROVE",
                    OrderDate = now.AddDays(-5),
                    ApprovedBy = "admin@vinacore.vn",
                    ApprovedDTimeUTC = now.AddDays(-4),
                    Remark = "Đã thanh toán 100%",
                    CreateBy = "seed",
                    CreatedAt = now.AddDays(-5)
                },
                new OrdOrderPO
                {
                    OrderPONo = "PO-2026-0003",
                    AreaCode = "KV-MT",
                    AreaName = "Miền Trung",
                    DealerCode = "DL-DN-03",
                    mdls_DealerSubName = "Đại lý Miền Trung Đà Nẵng",
                    CustomerCode = "KH-003",
                    ProductCode = "SP-HD-02",
                    ProductName = "Gói hợp đồng điện tử 1000",
                    TotalValOrdActual = 80_000_000m,
                    TotalValDiscountActual = 8_000_000m,
                    TotalPriceAfterDiscount = 72_000_000m,
                    TotalValPaid = 50_000_000m,
                    TotalValRemain = 22_000_000m,
                    OrdStatus = "DELIVERY",
                    OrderDate = now.AddDays(-7),
                    ApprovedBy = "admin@vinacore.vn",
                    ApprovedDTimeUTC = now.AddDays(-6),
                    Remark = "Đang bàn giao mã kích hoạt",
                    CreateBy = "seed",
                    CreatedAt = now.AddDays(-7)
                }
            );
            await db.SaveChangesAsync();
        }

        // 4. ZaloCustomerInfo (Mst_Customer/BindDataZaloCustomerInfo)
        if (!await db.ZaloCustomerInfos.AnyAsync())
        {
            db.ZaloCustomerInfos.AddRange(
                new ZaloCustomerInfo
                {
                    ZaloOAID = "284910384910",
                    user_id = "zl_84901000111",
                    display_name = "Nguyễn Minh Anh",
                    user_gender = "1",
                    user_id_by_app = "app_zl_001",
                    avatar = "",
                    PhoneNo = "0901000111",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ZaloCustomerInfo
                {
                    ZaloOAID = "284910384910",
                    user_id = "zl_84902000222",
                    display_name = "Trần Thị Hương",
                    user_gender = "2",
                    user_id_by_app = "app_zl_002",
                    avatar = "",
                    PhoneNo = "0902000222",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ZaloCustomerInfo
                {
                    ZaloOAID = "284910384910",
                    user_id = "zl_84903000333",
                    display_name = "Lê Hoàng Nam",
                    user_gender = "1",
                    user_id_by_app = "app_zl_003",
                    avatar = "",
                    PhoneNo = "0903000333",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 5. Đảm bảo mỗi ContractParty có UserToken + seed ContractVerifyOtp mẫu cho ESign
        var partiesNoToken = await db.Parties.Where(p => p.UserToken == null || p.UserToken == "").ToListAsync();
        if (partiesNoToken.Count > 0)
        {
            foreach (var p in partiesNoToken)
                p.UserToken = $"TK-{p.Id}-{p.ContractId}";
            await db.SaveChangesAsync();
        }

        if (!await db.ContractVerifyOtps.AnyAsync())
        {
            var firstContract = await db.Contracts.Include(c => c.Parties).OrderBy(c => c.Id).FirstOrDefaultAsync();
            var partyB = firstContract?.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB)
                         ?? firstContract?.Parties.FirstOrDefault();
            if (firstContract != null && partyB != null)
            {
                db.ContractVerifyOtps.Add(new ContractVerifyOtp
                {
                    OtpID = 1,
                    OtpCode = "A1B2C3",
                    ContractCode = firstContract.Code,
                    UserCodeSign = partyB.Email ?? partyB.Name,
                    PartyCode = partyB.PartyCode ?? $"PARTY_{partyB.Id}",
                    ChannelType = "EMAIL",
                    Recipient = partyB.Email ?? "partner@corp.vn",
                    QRCodePayload = $"QCONTRACT|OTP|{firstContract.Code}|{partyB.UserToken}",
                    CreatedDate = now,
                    EndDate = now.AddMinutes(15),
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        // 6. Đồng bộ ManageNotifies với SysUsers để bộ lọc MST của Map_UserInNotifyType khớp dữ liệu thật
        if (!await db.ManageNotifies.AnyAsync(x => x.UserCode == "admin@vinacore.vn"))
        {
            db.ManageNotifies.Add(new ManageNotify
            {
                UserCode = "admin@vinacore.vn",
                UserName = "Quản trị hệ thống HTC",
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

        var ddls = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "SysUserStopServices" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysUserStopServices" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "MST" TEXT NULL,
                "UserName" TEXT NULL,
                "ServiceStopReason" TEXT NOT NULL DEFAULT '1',
                "ServiceStopDetails" TEXT NULL,
                "RequestStatus" TEXT NOT NULL DEFAULT 'DRAFT',
                "SignData" TEXT NULL,
                "SignedBy" TEXT NULL,
                "SignedAt" TEXT NULL,
                "SubmittedAt" TEXT NULL,
                "Remark" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_SysUserStopServices_OrgId_UserCode_CreatedAt" ON "SysUserStopServices" ("OrgId", "UserCode", "CreatedAt");
            """,
            """
            CREATE TABLE IF NOT EXISTS "InvoiceLicenses" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_InvoiceLicenses" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "MST" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "PackageId" TEXT NULL,
                "TotalQty" TEXT NOT NULL DEFAULT '0',
                "TotalQtyIssued" TEXT NOT NULL DEFAULT '0',
                "TotalQtyUsed" TEXT NOT NULL DEFAULT '0',
                "TotalQtyCancel" TEXT NOT NULL DEFAULT '0',
                "Qty" TEXT NOT NULL DEFAULT '0',
                "QtyRemain" TEXT NOT NULL DEFAULT '0',
                "StartDate" TEXT NULL,
                "EndDate" TEXT NULL,
                "LicStatus" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_InvoiceLicenses_OrgId_MST" ON "InvoiceLicenses" ("OrgId", "MST");
            """,
            """
            CREATE TABLE IF NOT EXISTS "RptContractForDashboards" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_RptContractForDashboards" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "MST" TEXT NOT NULL DEFAULT '',
                "ReportType" TEXT NOT NULL DEFAULT '',
                "TotalValExchange" TEXT NOT NULL DEFAULT '0',
                "TotalQtyContract" TEXT NOT NULL DEFAULT '0',
                "TotalQty" TEXT NOT NULL DEFAULT '0',
                "TotalQtyIssued" TEXT NOT NULL DEFAULT '0',
                "TotalQtyUsed" TEXT NOT NULL DEFAULT '0',
                "TotalQtyCancel" TEXT NOT NULL DEFAULT '0',
                "QtyRemain" TEXT NOT NULL DEFAULT '0',
                "SnapshotDate" TEXT NOT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_RptContractForDashboards_OrgId_MST_ReportType" ON "RptContractForDashboards" ("OrgId", "MST", "ReportType");
            """,
            """
            CREATE TABLE IF NOT EXISTS "NotificationSettings" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_NotificationSettings" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "UserId" INTEGER NOT NULL DEFAULT 0,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "NetworkId" TEXT NULL,
                "Sound" INTEGER NOT NULL DEFAULT 1,
                "Popup" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_NotificationSettings_OrgId_UserCode" ON "NotificationSettings" ("OrgId", "UserCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "NotificationSettingItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_NotificationSettingItems" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "NotificationSettingId" INTEGER NOT NULL,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "SolutionCode" TEXT NOT NULL DEFAULT '',
                "SolutionName" TEXT NOT NULL DEFAULT '',
                "TypeCode" TEXT NULL,
                "Description" TEXT NULL,
                "Enable" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                CONSTRAINT "FK_NotificationSettingItems_NotificationSettings_NotificationSettingId" FOREIGN KEY ("NotificationSettingId") REFERENCES "NotificationSettings" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_NotificationSettingItems_OrgId_NotificationSettingId_SolutionCode" ON "NotificationSettingItems" ("OrgId", "NotificationSettingId", "SolutionCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "OrdOrderPOs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_OrdOrderPOs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "OrderPONo" TEXT NOT NULL DEFAULT '',
                "AreaCode" TEXT NULL,
                "AreaName" TEXT NULL,
                "DealerCode" TEXT NULL,
                "mdls_DealerSubName" TEXT NULL,
                "CustomerCode" TEXT NULL,
                "ProductCode" TEXT NULL,
                "ProductName" TEXT NULL,
                "TotalValOrdActual" TEXT NOT NULL DEFAULT '0',
                "TotalValDiscountActual" TEXT NOT NULL DEFAULT '0',
                "TotalPriceAfterDiscount" TEXT NOT NULL DEFAULT '0',
                "TotalValPaid" TEXT NOT NULL DEFAULT '0',
                "TotalValRemain" TEXT NOT NULL DEFAULT '0',
                "OrdStatus" TEXT NOT NULL DEFAULT 'PENDING',
                "OrderDate" TEXT NOT NULL,
                "Remark" TEXT NULL,
                "CreateBy" TEXT NULL,
                "ApprovedBy" TEXT NULL,
                "ApprovedDTimeUTC" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                "UpdatedAt" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_OrdOrderPOs_OrgId_OrderPONo" ON "OrdOrderPOs" ("OrgId", "OrderPONo");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ZaloCustomerInfos" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ZaloCustomerInfos" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ZaloOAID" TEXT NOT NULL DEFAULT '',
                "user_id" TEXT NOT NULL DEFAULT '',
                "display_name" TEXT NOT NULL DEFAULT '',
                "user_gender" TEXT NULL,
                "user_id_by_app" TEXT NULL,
                "avatar" TEXT NULL,
                "PhoneNo" TEXT NULL,
                "CustomerCodeSys" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ZaloCustomerInfos_OrgId_user_id" ON "ZaloCustomerInfos" ("OrgId", "user_id");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractVerifyOtps" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractVerifyOtps" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "OtpID" INTEGER NOT NULL DEFAULT 0,
                "OtpCode" TEXT NOT NULL DEFAULT '',
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "UserCodeSign" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NULL,
                "ChannelType" TEXT NOT NULL DEFAULT 'EMAIL',
                "Recipient" TEXT NULL,
                "QRCodePayload" TEXT NULL,
                "CreatedDate" TEXT NOT NULL,
                "EndDate" TEXT NOT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "VerifiedAt" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_ContractVerifyOtps_OrgId_ContractCode_UserCodeSign_OtpCode" ON "ContractVerifyOtps" ("OrgId", "ContractCode", "UserCodeSign", "OtpCode");
            """
        };

        foreach (var ddl in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

        // Bổ sung cột ZaloUserID trên Customers nếu DB cũ chưa có
        await EnsureSqliteColumnAsync(conn, "Customers", "ZaloUserID", "TEXT");
    }

    private static async Task EnsureSqliteColumnAsync(System.Data.Common.DbConnection conn, string table, string colName, string sqliteType)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) existing.Add(reader.GetString(1));
        }
        if (existing.Count == 0 || existing.Contains(colName)) return;
        await using var alter = conn.CreateCommand();
        alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{colName}\" {sqliteType};";
        await alter.ExecuteNonQueryAsync();
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysUserStopServices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"UserName\" text NULL, \"ServiceStopReason\" text NOT NULL DEFAULT '1', \"ServiceStopDetails\" text NULL, \"RequestStatus\" text NOT NULL DEFAULT 'DRAFT', \"SignData\" text NULL, \"SignedBy\" text NULL, \"SignedAt\" timestamp NULL, \"SubmittedAt\" timestamp NULL, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_SysUserStopServices_OrgId_UserCode_CreatedAt\" ON minicontract.\"SysUserStopServices\" (\"OrgId\", \"UserCode\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"InvoiceLicenses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"PackageId\" text NULL, \"TotalQty\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyIssued\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyUsed\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyCancel\" numeric(18,2) NOT NULL DEFAULT 0, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyRemain\" numeric(18,2) NOT NULL DEFAULT 0, \"StartDate\" timestamp NULL, \"EndDate\" timestamp NULL, \"LicStatus\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceLicenses_OrgId_MST\" ON minicontract.\"InvoiceLicenses\" (\"OrgId\", \"MST\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"RptContractForDashboards\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"ReportType\" text NOT NULL DEFAULT '', \"TotalValExchange\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyContract\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQty\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyIssued\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyUsed\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyCancel\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyRemain\" numeric(18,2) NOT NULL DEFAULT 0, \"SnapshotDate\" timestamp NOT NULL DEFAULT now(), \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_RptContractForDashboards_OrgId_MST_ReportType\" ON minicontract.\"RptContractForDashboards\" (\"OrgId\", \"MST\", \"ReportType\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"NotificationSettings\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserId\" bigint NOT NULL DEFAULT 0, \"UserCode\" text NOT NULL DEFAULT '', \"NetworkId\" text NULL, \"Sound\" boolean NOT NULL DEFAULT true, \"Popup\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotificationSettings_OrgId_UserCode\" ON minicontract.\"NotificationSettings\" (\"OrgId\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"NotificationSettingItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NotificationSettingId\" integer NOT NULL REFERENCES minicontract.\"NotificationSettings\"(\"Id\") ON DELETE CASCADE, \"UserCode\" text NOT NULL DEFAULT '', \"SolutionCode\" text NOT NULL DEFAULT '', \"SolutionName\" text NOT NULL DEFAULT '', \"TypeCode\" text NULL, \"Description\" text NULL, \"Enable\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotificationSettingItems_OrgId_NotificationSettingId_SolutionCode\" ON minicontract.\"NotificationSettingItems\" (\"OrgId\", \"NotificationSettingId\", \"SolutionCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"OrdOrderPOs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrderPONo\" text NOT NULL DEFAULT '', \"AreaCode\" text NULL, \"AreaName\" text NULL, \"DealerCode\" text NULL, \"mdls_DealerSubName\" text NULL, \"CustomerCode\" text NULL, \"ProductCode\" text NULL, \"ProductName\" text NULL, \"TotalValOrdActual\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValDiscountActual\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalPriceAfterDiscount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValPaid\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValRemain\" numeric(18,2) NOT NULL DEFAULT 0, \"OrdStatus\" text NOT NULL DEFAULT 'PENDING', \"OrderDate\" timestamp NOT NULL DEFAULT now(), \"Remark\" text NULL, \"CreateBy\" text NULL, \"ApprovedBy\" text NULL, \"ApprovedDTimeUTC\" timestamp NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OrdOrderPOs_OrgId_OrderPONo\" ON minicontract.\"OrdOrderPOs\" (\"OrgId\", \"OrderPONo\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ZaloCustomerInfos\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ZaloOAID\" text NOT NULL DEFAULT '', \"user_id\" text NOT NULL DEFAULT '', \"display_name\" text NOT NULL DEFAULT '', \"user_gender\" text NULL, \"user_id_by_app\" text NULL, \"avatar\" text NULL, \"PhoneNo\" text NULL, \"CustomerCodeSys\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ZaloCustomerInfos_OrgId_user_id\" ON minicontract.\"ZaloCustomerInfos\" (\"OrgId\", \"user_id\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractVerifyOtps\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OtpID\" bigint NOT NULL DEFAULT 0, \"OtpCode\" text NOT NULL DEFAULT '', \"ContractCode\" text NOT NULL DEFAULT '', \"UserCodeSign\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"ChannelType\" text NOT NULL DEFAULT 'EMAIL', \"Recipient\" text NULL, \"QRCodePayload\" text NULL, \"CreatedDate\" timestamp NOT NULL DEFAULT now(), \"EndDate\" timestamp NOT NULL DEFAULT now(), \"FlagActive\" boolean NOT NULL DEFAULT true, \"VerifiedAt\" timestamp NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractVerifyOtps_OrgId_ContractCode_UserCodeSign_OtpCode\" ON minicontract.\"ContractVerifyOtps\" (\"OrgId\", \"ContractCode\", \"UserCodeSign\", \"OtpCode\")",
            "ALTER TABLE minicontract.\"Customers\" ADD COLUMN IF NOT EXISTS \"ZaloUserID\" text"
        };
        var tables = new[]
        {
            "SysUserStopServices", "InvoiceLicenses", "RptContractForDashboards",
            "NotificationSettings", "NotificationSettingItems", "OrdOrderPOs",
            "ZaloCustomerInfos", "ContractVerifyOtps"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("W3 DDL: " + ex.Message); }
    }
}
