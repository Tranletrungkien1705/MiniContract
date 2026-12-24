using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho 12 màn Turbo-B Wave 2 (SQLite + PostgreSQL).
/// Khắc phục bẫy #28: EnsureCreated() bỏ qua khi DB đã tồn tại từ Wave trước.
/// </summary>
public static class TurboBWave2Seeder
{
    private static readonly (string Name, string SqliteType, string PgType)[] ContractTypeW2Cols =
    [
        ("SourceOrgID", "TEXT", "text"),
        ("NetworkID", "TEXT", "text"),
        ("LogLUDTimeUTC", "TEXT", "timestamp"),
        ("LogLUBy", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] CustomerGroupW2Cols =
    [
        ("SourceOrgID", "TEXT", "text"),
        ("NetworkID", "TEXT", "text"),
        ("CustomerGrpCodeParent", "TEXT", "text"),
        ("CustomerGrpBUCode", "TEXT", "text"),
        ("CustomerGrpBUPattern", "TEXT", "text"),
        ("CustomerGrpLevel", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("CodeGuid", "TEXT", "text"),
        ("LogLUDTimeUTC", "TEXT", "timestamp"),
        ("LogLUBy", "TEXT", "text"),
    ];

    private static readonly (string Name, string SqliteType, string PgType)[] CustomerSourceW2Cols =
    [
        ("SourceOrgID", "TEXT", "text"),
        ("NetworkID", "TEXT", "text"),
        ("CustomerSourceCodeParent", "TEXT", "text"),
        ("CustomerSourceBUCode", "TEXT", "text"),
        ("CustomerSourceBUPattern", "TEXT", "text"),
        ("CustomerSourceLevel", "INTEGER NOT NULL DEFAULT 0", "integer NOT NULL DEFAULT 0"),
        ("CustomerSourceDesc", "TEXT", "text"),
        ("LogLUDTimeUTC", "TEXT", "timestamp"),
        ("LogLUBy", "TEXT", "text"),
    ];

    public static async Task MigrateAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateAsync(db);
        var now = DateTime.UtcNow;
        var orgStr = TenantContext.DefaultOrgId.ToString();

        // Bổ sung thông tin phân cấp cho CustomerGroups & CustomerSources & ContractTypes hiện có
        var cgRows = await db.CustomerGroups.ToListAsync();
        if (cgRows.Count > 0 && cgRows.All(x => string.IsNullOrEmpty(x.CustomerGrpBUPattern)))
        {
            foreach (var g in cgRows)
            {
                g.OrgID ??= orgStr;
                g.NetworkID ??= "NET01";
                g.CustomerGrpBUCode ??= g.CustomerGrpCode;
                g.CustomerGrpBUPattern ??= g.CustomerGrpCode;
                g.CodeGuid ??= Guid.NewGuid().ToString("N");
                g.LogLUDTimeUTC ??= now;
                g.LogLUBy ??= "seed";
            }
            if (!cgRows.Any(x => x.CustomerGrpCode == "KH-DN-VIP"))
            {
                db.CustomerGroups.Add(new CustomerGroup
                {
                    CustomerGrpCode = "KH-DN-VIP",
                    CustomerGrpName = "Doanh nghiệp chiến lược (VIP)",
                    CustomerGrpCodeParent = "KH-DN",
                    CustomerGrpBUCode = "KH-DN-VIP",
                    CustomerGrpBUPattern = "KH-DN/KH-DN-VIP",
                    CustomerGrpLevel = 1,
                    CustomerGrpDesc = "Khách hàng doanh nghiệp ký > 50 HĐ/năm",
                    OrgID = orgStr,
                    NetworkID = "NET01",
                    CodeGuid = Guid.NewGuid().ToString("N"),
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }

        var csRows = await db.CustomerSources.ToListAsync();
        if (csRows.Count > 0 && csRows.All(x => string.IsNullOrEmpty(x.CustomerSourceBUPattern)))
        {
            foreach (var s in csRows)
            {
                s.OrgID ??= orgStr;
                s.NetworkID ??= "NET01";
                s.CustomerSourceBUCode ??= s.CustomerSourceCode;
                s.CustomerSourceBUPattern ??= s.CustomerSourceCode;
                s.LogLUDTimeUTC ??= now;
                s.LogLUBy ??= "seed";
            }
            if (!csRows.Any(x => x.CustomerSourceCode == "WEB-ADS"))
            {
                db.CustomerSources.Add(new CustomerSource
                {
                    CustomerSourceCode = "WEB-ADS",
                    CustomerSourceName = "Quảng cáo tìm kiếm (Google/FB)",
                    CustomerSourceCodeParent = "WEB",
                    CustomerSourceBUCode = "WEB-ADS",
                    CustomerSourceBUPattern = "WEB/WEB-ADS",
                    CustomerSourceLevel = 1,
                    CustomerSourceDesc = "Nguồn khách hàng từ chiến dịch Digital Ads",
                    OrgID = orgStr,
                    NetworkID = "NET01",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }

        // 1. Mst_Province
        if (!await db.ProvinceMasters.AnyAsync())
        {
            db.ProvinceMasters.AddRange(
                new ProvinceMaster { ProvinceCode = "01", ProvinceName = "Thành phố Hà Nội", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ProvinceMaster { ProvinceCode = "79", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ProvinceMaster { ProvinceCode = "48", ProvinceName = "Thành phố Đà Nẵng", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ProvinceMaster { ProvinceCode = "31", ProvinceName = "Thành phố Hải Phòng", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ProvinceMaster { ProvinceCode = "92", ProvinceName = "Thành phố Cần Thơ", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Mst_District
        if (!await db.DistrictMasters.AnyAsync())
        {
            db.DistrictMasters.AddRange(
                new DistrictMaster { DistrictCode = "001", ProvinceCode = "01", DistrictName = "Quận Ba Đình", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new DistrictMaster { DistrictCode = "005", ProvinceCode = "01", DistrictName = "Quận Cầu Giấy", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new DistrictMaster { DistrictCode = "006", ProvinceCode = "01", DistrictName = "Quận Đống Đa", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new DistrictMaster { DistrictCode = "760", ProvinceCode = "79", DistrictName = "Quận 1", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new DistrictMaster { DistrictCode = "769", ProvinceCode = "79", DistrictName = "Thành phố Thủ Đức", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new DistrictMaster { DistrictCode = "492", ProvinceCode = "48", DistrictName = "Quận Hải Châu", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // 3. Mst_Ward
        if (!await db.WardMasters.AnyAsync())
        {
            db.WardMasters.AddRange(
                new WardMaster { WardCode = "00001", NetworkID = "NET01", ProvinceCode = "01", DistrictCode = "001", WardName = "Phường Phúc Xá", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new WardMaster { WardCode = "00157", NetworkID = "NET01", ProvinceCode = "01", DistrictCode = "005", WardName = "Phường Dịch Vọng", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new WardMaster { WardCode = "00166", NetworkID = "NET01", ProvinceCode = "01", DistrictCode = "005", WardName = "Phường Trung Hòa", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new WardMaster { WardCode = "26734", NetworkID = "NET01", ProvinceCode = "79", DistrictCode = "760", WardName = "Phường Bến Nghé", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new WardMaster { WardCode = "26806", NetworkID = "NET01", ProvinceCode = "79", DistrictCode = "769", WardName = "Phường Thảo Điền", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new WardMaster { WardCode = "20206", NetworkID = "NET01", ProvinceCode = "48", DistrictCode = "492", WardName = "Phường Thạch Thang", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Mst_Area & Mst_CustomerInArea
        if (!await db.AreaMasters.AnyAsync())
        {
            db.AreaMasters.AddRange(
                new AreaMaster { OrgID = orgStr, NetworkID = "NET01", AreaCode = "KV-MB", AreaCodeParent = null, AreaBUCode = "KV-MB", AreaBUPattern = "KV-MB", AreaLevel = 0, AreaName = "Khu vực Miền Bắc", AreaDesc = "Thị trường phía Bắc", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new AreaMaster { OrgID = orgStr, NetworkID = "NET01", AreaCode = "KV-HN", AreaCodeParent = "KV-MB", AreaBUCode = "KV-HN", AreaBUPattern = "KV-MB/KV-HN", AreaLevel = 1, AreaName = "Hà Nội & Lân cận", AreaDesc = "Vùng trọng điểm Hà Nội", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new AreaMaster { OrgID = orgStr, NetworkID = "NET01", AreaCode = "KV-MT", AreaCodeParent = null, AreaBUCode = "KV-MT", AreaBUPattern = "KV-MT", AreaLevel = 0, AreaName = "Khu vực Miền Trung", AreaDesc = "Đà Nẵng - Huế - Nha Trang", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new AreaMaster { OrgID = orgStr, NetworkID = "NET01", AreaCode = "KV-MN", AreaCodeParent = null, AreaBUCode = "KV-MN", AreaBUPattern = "KV-MN", AreaLevel = 0, AreaName = "Khu vực Miền Nam", AreaDesc = "TP.HCM và các tỉnh phía Nam", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.CustomerInAreas.AnyAsync())
        {
            var firstCust = await db.Customers.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (firstCust != null && !string.IsNullOrWhiteSpace(firstCust.CustomerCodeSys))
            {
                db.CustomerInAreas.Add(new CustomerInArea
                {
                    CustomerCodeSys = firstCust.CustomerCodeSys,
                    AreaCode = "KV-HN",
                    OrgID = orgStr,
                    NetworkID = "NET01",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        // 5. Mst_GovIDType
        if (!await db.GovIdTypeMasters.AnyAsync())
        {
            db.GovIdTypeMasters.AddRange(
                new GovIdTypeMaster { GovIDType = "CCCD", NetworkID = "NET01", GovIDTypeName = "Căn cước công dân", Remark = "12 số gắn chip / VNeID", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new GovIdTypeMaster { GovIDType = "CMND", NetworkID = "NET01", GovIDTypeName = "Chứng minh nhân dân", Remark = "9 số hoặc 12 số cũ", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new GovIdTypeMaster { GovIDType = "PASSPORT", NetworkID = "NET01", GovIDTypeName = "Hộ chiếu (Passport)", Remark = "Dùng cho người nước ngoài / công dân xuất nhập cảnh", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new GovIdTypeMaster { GovIDType = "DKKD", NetworkID = "NET01", GovIDTypeName = "Giấy chứng nhận ĐKKD / MST", Remark = "Giấy tờ pháp nhân doanh nghiệp", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // 6. Sys_UserInGroup
        if (!await db.SysUserInGroups.AnyAsync())
        {
            var users = await db.SysUsers.Where(u => u.UserCode == "admin@vinacore.vn" || u.UserCode == "phapche@vinacore.vn" || u.UserCode == "kinhdoanh@vinacore.vn").OrderBy(u => u.Id).ToListAsync();
            if (users.Count > 0)
            {
                db.SysUserInGroups.Add(new SysUserInGroup { GroupCode = "GRP_ADMIN", UserCode = users[0].UserCode, MST = "0106026495", LogLUDTimeUTC = now, LogLUBy = "seed" });
                foreach (var u in users.Skip(1))
                    db.SysUserInGroups.Add(new SysUserInGroup { GroupCode = "GRP_LEGAL", UserCode = u.UserCode, MST = "0100112233", LogLUDTimeUTC = now, LogLUBy = "seed" });
                await db.SaveChangesAsync();
            }
        }

        // 7. Mst_ManageNotify, Mst_NotifyType, Map_UserInNotifyType
        if (!await db.ManageNotifies.AnyAsync())
        {
            db.ManageNotifies.AddRange(
                new ManageNotify { UserCode = "admin@vinacore.vn", UserName = "Quản trị viên Hệ thống", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ManageNotify { UserCode = "ketoan@vinacore.vn", UserName = "Nguyễn Thu Hà (Kế toán)", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new ManageNotify { UserCode = "phapche@vinacore.vn", UserName = "Trần Minh Tuấn (Pháp chế)", LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.NotifyTypeMasters.AnyAsync())
        {
            db.NotifyTypeMasters.AddRange(
                new NotifyTypeMaster { NotifyType = "CONTRACT_SIGN", NotifyDesc = "Ký hợp đồng", DefaultActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new NotifyTypeMaster { NotifyType = "CONTRACT_CANCEL", NotifyDesc = "Hủy hợp đồng", DefaultActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new NotifyTypeMaster { NotifyType = "CONTRACT_EXPIRE", NotifyDesc = "Sắp hết hiệu lực", DefaultActive = false, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new NotifyTypeMaster { NotifyType = "SYS_ALERT", NotifyDesc = "Cảnh báo hệ thống", DefaultActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.UserInNotifyTypes.AnyAsync())
        {
            db.UserInNotifyTypes.AddRange(
                new UserInNotifyType { UserCode = "admin@vinacore.vn", NotifyType = "CONTRACT_SIGN", FlagNotify = "1", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new UserInNotifyType { UserCode = "admin@vinacore.vn", NotifyType = "CONTRACT_CANCEL", FlagNotify = "1", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new UserInNotifyType { UserCode = "admin@vinacore.vn", NotifyType = "SYS_ALERT", FlagNotify = "1", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new UserInNotifyType { UserCode = "ketoan@vinacore.vn", NotifyType = "CONTRACT_SIGN", FlagNotify = "1", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new UserInNotifyType { UserCode = "phapche@vinacore.vn", NotifyType = "CONTRACT_EXPIRE", FlagNotify = "1", LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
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
            CREATE TABLE IF NOT EXISTS "ProvinceMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProvinceMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProvinceCode" TEXT NOT NULL DEFAULT '',
                "ProvinceName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProvinceMasters_OrgId_ProvinceCode\" ON \"ProvinceMasters\" (\"OrgId\", \"ProvinceCode\");",
            """
            CREATE TABLE IF NOT EXISTS "DistrictMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_DistrictMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "DistrictCode" TEXT NOT NULL DEFAULT '',
                "ProvinceCode" TEXT NOT NULL DEFAULT '',
                "DistrictName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DistrictMasters_OrgId_DistrictCode\" ON \"DistrictMasters\" (\"OrgId\", \"DistrictCode\");",
            """
            CREATE TABLE IF NOT EXISTS "WardMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_WardMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "WardCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "ProvinceCode" TEXT NOT NULL DEFAULT '',
                "DistrictCode" TEXT NOT NULL DEFAULT '',
                "WardName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WardMasters_OrgId_WardCode\" ON \"WardMasters\" (\"OrgId\", \"WardCode\");",
            """
            CREATE TABLE IF NOT EXISTS "AreaMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AreaMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "AreaCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "AreaCodeParent" TEXT NULL,
                "AreaBUCode" TEXT NULL,
                "AreaBUPattern" TEXT NULL,
                "AreaLevel" INTEGER NOT NULL DEFAULT 0,
                "AreaName" TEXT NOT NULL DEFAULT '',
                "AreaDesc" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_AreaMasters_OrgId_AreaCode\" ON \"AreaMasters\" (\"OrgId\", \"AreaCode\");",
            """
            CREATE TABLE IF NOT EXISTS "CustomerInAreas" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerInAreas" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "CustomerCodeSys" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "AreaCode" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerInAreas_OrgId_CustomerCodeSys_AreaCode\" ON \"CustomerInAreas\" (\"OrgId\", \"CustomerCodeSys\", \"AreaCode\");",
            """
            CREATE TABLE IF NOT EXISTS "GovIdTypeMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_GovIdTypeMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "GovIDType" TEXT NOT NULL DEFAULT '',
                "NetworkID" TEXT NULL,
                "GovIDTypeName" TEXT NOT NULL DEFAULT '',
                "Remark" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_GovIdTypeMasters_OrgId_GovIDType\" ON \"GovIdTypeMasters\" (\"OrgId\", \"GovIDType\");",
            """
            CREATE TABLE IF NOT EXISTS "SysUserInGroups" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysUserInGroups" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "GroupCode" TEXT NOT NULL DEFAULT '',
                "UserCode" TEXT NOT NULL DEFAULT '',
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                "MST" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserInGroups_OrgId_GroupCode_UserCode\" ON \"SysUserInGroups\" (\"OrgId\", \"GroupCode\", \"UserCode\");",
            """
            CREATE TABLE IF NOT EXISTS "ManageNotifies" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ManageNotifies" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "UserName" TEXT NOT NULL DEFAULT '',
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ManageNotifies_OrgId_UserCode\" ON \"ManageNotifies\" (\"OrgId\", \"UserCode\");",
            """
            CREATE TABLE IF NOT EXISTS "NotifyTypeMasters" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_NotifyTypeMasters" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "NotifyType" TEXT NOT NULL DEFAULT '',
                "NotifyDesc" TEXT NOT NULL DEFAULT '',
                "DefaultActive" INTEGER NOT NULL DEFAULT 0,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotifyTypeMasters_OrgId_NotifyType\" ON \"NotifyTypeMasters\" (\"OrgId\", \"NotifyType\");",
            """
            CREATE TABLE IF NOT EXISTS "UserInNotifyTypes" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_UserInNotifyTypes" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "UserCode" TEXT NOT NULL DEFAULT '',
                "NotifyType" TEXT NOT NULL DEFAULT '',
                "FlagNotify" TEXT NOT NULL DEFAULT '0',
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_UserInNotifyTypes_OrgId_UserCode_NotifyType\" ON \"UserInNotifyTypes\" (\"OrgId\", \"UserCode\", \"NotifyType\");"
        };

        foreach (var ddl in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

        await EnsureSqliteColumnsAsync(conn, "ContractTypes", ContractTypeW2Cols);
        await EnsureSqliteColumnsAsync(conn, "CustomerGroups", CustomerGroupW2Cols);
        await EnsureSqliteColumnsAsync(conn, "CustomerSources", CustomerSourceW2Cols);

        // Chuẩn hóa FinishType cũ (NORMAL/EXPIRED -> FINISHED, MUTUAL/BREACH -> STOPPED) nếu DB cũ còn lưu
        await using (var normCmd = conn.CreateCommand())
        {
            normCmd.CommandText = """
                UPDATE "FinishedContractReasons" SET "FinishType" = 'FINISHED' WHERE "FinishType" IN ('NORMAL', 'EXPIRED');
                UPDATE "FinishedContractReasons" SET "FinishType" = 'STOPPED' WHERE "FinishType" IN ('MUTUAL', 'BREACH');
                """;
            try { await normCmd.ExecuteNonQueryAsync(); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("W2 Norm: " + ex.Message); }
        }
    }

    private static async Task EnsureSqliteColumnsAsync(System.Data.Common.DbConnection conn, string table, (string Name, string SqliteType, string PgType)[] cols)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) existing.Add(reader.GetString(1));
        }
        if (existing.Count == 0) return;
        foreach (var (name, sqliteType, _) in cols)
        {
            if (existing.Contains(name)) continue;
            await using var alter = conn.CreateCommand();
            alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{name}\" {sqliteType};";
            await alter.ExecuteNonQueryAsync();
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProvinceMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProvinceCode\" text NOT NULL DEFAULT '', \"ProvinceName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProvinceMasters_OrgId_ProvinceCode\" ON minicontract.\"ProvinceMasters\" (\"OrgId\", \"ProvinceCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"DistrictMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DistrictCode\" text NOT NULL DEFAULT '', \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DistrictMasters_OrgId_DistrictCode\" ON minicontract.\"DistrictMasters\" (\"OrgId\", \"DistrictCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"WardMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"WardCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictCode\" text NOT NULL DEFAULT '', \"WardName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WardMasters_OrgId_WardCode\" ON minicontract.\"WardMasters\" (\"OrgId\", \"WardCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"AreaMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"AreaCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"AreaCodeParent\" text NULL, \"AreaBUCode\" text NULL, \"AreaBUPattern\" text NULL, \"AreaLevel\" integer NOT NULL DEFAULT 0, \"AreaName\" text NOT NULL DEFAULT '', \"AreaDesc\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_AreaMasters_OrgId_AreaCode\" ON minicontract.\"AreaMasters\" (\"OrgId\", \"AreaCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"CustomerInAreas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"AreaCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerInAreas_OrgId_CustomerCodeSys_AreaCode\" ON minicontract.\"CustomerInAreas\" (\"OrgId\", \"CustomerCodeSys\", \"AreaCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"GovIdTypeMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GovIDType\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"GovIDTypeName\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_GovIdTypeMasters_OrgId_GovIDType\" ON minicontract.\"GovIdTypeMasters\" (\"OrgId\", \"GovIDType\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysUserInGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL, \"MST\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserInGroups_OrgId_GroupCode_UserCode\" ON minicontract.\"SysUserInGroups\" (\"OrgId\", \"GroupCode\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ManageNotifies\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ManageNotifies_OrgId_UserCode\" ON minicontract.\"ManageNotifies\" (\"OrgId\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"NotifyTypeMasters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NotifyType\" text NOT NULL DEFAULT '', \"NotifyDesc\" text NOT NULL DEFAULT '', \"DefaultActive\" boolean NOT NULL DEFAULT false, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotifyTypeMasters_OrgId_NotifyType\" ON minicontract.\"NotifyTypeMasters\" (\"OrgId\", \"NotifyType\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"UserInNotifyTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"NotifyType\" text NOT NULL DEFAULT '', \"FlagNotify\" text NOT NULL DEFAULT '0', \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_UserInNotifyTypes_OrgId_UserCode_NotifyType\" ON minicontract.\"UserInNotifyTypes\" (\"OrgId\", \"UserCode\", \"NotifyType\")",
        };
        var tables = new[]
        {
            "ProvinceMasters", "DistrictMasters", "WardMasters", "AreaMasters", "CustomerInAreas",
            "GovIdTypeMasters", "SysUserInGroups", "ManageNotifies", "NotifyTypeMasters", "UserInNotifyTypes"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var (name, _, pgType) in ContractTypeW2Cols)
            sql.Add($"ALTER TABLE minicontract.\"ContractTypes\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in CustomerGroupW2Cols)
            sql.Add($"ALTER TABLE minicontract.\"CustomerGroups\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var (name, _, pgType) in CustomerSourceW2Cols)
            sql.Add($"ALTER TABLE minicontract.\"CustomerSources\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        // Chuẩn hóa FinishType cũ (NORMAL/EXPIRED -> FINISHED, MUTUAL/BREACH -> STOPPED) nếu DB Postgres cũ còn lưu
        sql.Add("UPDATE minicontract.\"FinishedContractReasons\" SET \"FinishType\" = 'FINISHED' WHERE \"FinishType\" IN ('NORMAL', 'EXPIRED')");
        sql.Add("UPDATE minicontract.\"FinishedContractReasons\" SET \"FinishType\" = 'STOPPED' WHERE \"FinishType\" IN ('MUTUAL', 'BREACH')");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("W2 DDL: " + ex.Message); }
    }
}
