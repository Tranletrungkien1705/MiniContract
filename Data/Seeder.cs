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
            """
        };
        foreach (var ddl in createTables)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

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
