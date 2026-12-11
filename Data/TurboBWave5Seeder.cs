using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho 9 màn Turbo-B Wave 5 FINAL (SQLite + PostgreSQL).
/// Khắc phục bẫy #28: EnsureCreated() bỏ qua khi DB đã tồn tại từ Wave trước.
/// </summary>
public static class TurboBWave5Seeder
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

        // 1. Seed ProductVariantExtensions cho các sản phẩm BASEPRD/L2PRD
        var rootPrd = await db.Products.OrderBy(x => x.Id).FirstOrDefaultAsync(x => x.ProductLevelSys == "ROOTPRD");
        if (rootPrd != null)
        {
            var baseCode = rootPrd.ProductCode + "-BASE";
            var l2Code = rootPrd.ProductCode + "-HOP";
            if (!await db.Products.AnyAsync(x => x.ProductCode == baseCode))
            {
                db.Products.Add(new Product
                {
                    NetworkID = rootPrd.NetworkID ?? "NET01",
                    ProductCode = baseCode,
                    ProductLevelSys = "BASEPRD",
                    ProductCodeUser = rootPrd.ProductCodeUser + "-B1",
                    BrandCode = rootPrd.BrandCode,
                    BrandName = rootPrd.BrandName,
                    ProductType = rootPrd.ProductType,
                    ProductTypeName = rootPrd.ProductTypeName,
                    ProductGrpCode = rootPrd.ProductGrpCode,
                    ProductGrpName = rootPrd.ProductGrpName,
                    ProductName = rootPrd.ProductName + " (Đơn vị cơ bản)",
                    ProductCodeBase = baseCode,
                    ProductCodeRoot = rootPrd.ProductCode,
                    ProductDelType = "RootBasePrd",
                    UnitCode = string.IsNullOrWhiteSpace(rootPrd.UnitCode) ? "Cái" : rootPrd.UnitCode,
                    ValConvert = 1m,
                    FlagBuy = rootPrd.FlagBuy,
                    FlagSell = rootPrd.FlagSell,
                    UPBuy = rootPrd.UPBuy,
                    UPSell = rootPrd.UPSell,
                    QtyEffSt = rootPrd.QtyEffSt,
                    VATRateCode = rootPrd.VATRateCode ?? "10",
                    VATRate = rootPrd.VATRate,
                    FlagActive = true,
                    CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
            if (!await db.Products.AnyAsync(x => x.ProductCode == l2Code))
            {
                db.Products.Add(new Product
                {
                    NetworkID = rootPrd.NetworkID ?? "NET01",
                    ProductCode = l2Code,
                    ProductLevelSys = "L2PRD",
                    ProductCodeUser = rootPrd.ProductCodeUser + "-HOP",
                    BrandCode = rootPrd.BrandCode,
                    BrandName = rootPrd.BrandName,
                    ProductType = rootPrd.ProductType,
                    ProductTypeName = rootPrd.ProductTypeName,
                    ProductGrpCode = rootPrd.ProductGrpCode,
                    ProductGrpName = rootPrd.ProductGrpName,
                    ProductName = rootPrd.ProductName + " (Hộp 10)",
                    ProductCodeBase = baseCode,
                    ProductCodeRoot = rootPrd.ProductCode,
                    ProductDelType = "L2PRD",
                    UnitCode = "Hộp",
                    ValConvert = 10m,
                    FlagBuy = rootPrd.FlagBuy,
                    FlagSell = rootPrd.FlagSell,
                    UPBuy = rootPrd.UPBuy * 10m,
                    UPSell = rootPrd.UPSell * 10m,
                    QtyEffSt = rootPrd.QtyEffSt,
                    VATRateCode = rootPrd.VATRateCode ?? "10",
                    VATRate = rootPrd.VATRate,
                    FlagActive = true,
                    CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.ProductVariantExtensions.AnyAsync())
        {
            var prds = await db.Products.OrderBy(x => x.Id).Take(6).ToListAsync();
            foreach (var p in prds)
            {
                db.ProductVariantExtensions.Add(new ProductVariantExtension
                {
                    ProductId = p.Id,
                    ProductCode = p.ProductCode,
                    OrgID = "ORG01",
                    ClientDelType = p.ProductCode == p.ProductCodeRoot ? "RootBasePrd" : "BasePrd",
                    DTimeUsed = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }

        // 2. ContractPartyExtendedInfos cho Parties đã seed
        if (!await db.ContractPartyExtendedInfos.AnyAsync())
        {
            var parties = await db.Parties.Include(x => x.Contract).OrderBy(x => x.Id).Take(6).ToListAsync();
            foreach (var pt in parties)
            {
                db.ContractPartyExtendedInfos.Add(new ContractPartyExtendedInfo
                {
                    ContractPartyId = pt.Id,
                    ContractCode = pt.Contract?.Code ?? "HD-2026-0001",
                    PartyCode = pt.PartyCode ?? (pt.Role == PartyRole.PartyA ? "PARTY_A" : "PARTY_B"),
                    OrgID = "ORG01",
                    NetworkID = "NET01",
                    NetworkIDParty = "NET01",
                    OrgIDParty = pt.Role == PartyRole.PartyA ? "ORG01" : "PARTNER01",
                    PartyName = pt.Role == PartyRole.PartyA ? "Bên A" : "Bên B",
                    UserCodeSign = pt.Email ?? "signer@example.com",
                    UserNameSign = pt.Name,
                    SignPosition = pt.RepresentPosition ?? "Giám đốc",
                    EmailSend = pt.Email,
                    ContractType = "HDKT",
                    ContractTypeName = "Hợp đồng kinh tế",
                    FlagActive = true,
                    FlagCheckPageSign = pt.Role != PartyRole.PartyA,
                    ContractFileVersion = "1.0",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }

        // 3. ContractPartyUsers (Contract_ContractUser.cs)
        var firstContract = await db.Contracts.OrderBy(x => x.Id).FirstOrDefaultAsync();
        var cCode = firstContract?.Code ?? "HD-2026-0001";
        if (!await db.ContractPartyUsers.AnyAsync())
        {
            db.ContractPartyUsers.AddRange(
                new ContractPartyUser
                {
                    ContractCode = cCode,
                    PartyCode = "PARTY_A",
                    UserCodeSysSign = "USR-A-01",
                    Idx = 1,
                    UserCodeSign = "admin@vinacore.vn",
                    UserToken = "TOK-A-01",
                    UserNameSign = "Nguyễn Văn An",
                    UserEmail = "admin@vinacore.vn",
                    UserPhone = "0901000111",
                    UserSignSatus = "PENDING",
                    FlagSendUser = false,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ContractPartyUser
                {
                    ContractCode = cCode,
                    PartyCode = "PARTY_B",
                    UserCodeSysSign = "USR-B-01",
                    Idx = 1,
                    UserCodeSign = "doitac@example.com",
                    UserToken = "TOK-B-01",
                    UserNameSign = "Trần Thị Bình",
                    UserEmail = "doitac@example.com",
                    UserPhone = "0902000222",
                    UserSignSatus = "PENDING",
                    FlagSendUser = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 4. ParamContractElements (Mst_ParamContractElement.cs) — seed bổ sung từng mã nếu chưa có
        var existingParamCodes = (await db.ParamContractElements.Select(x => x.ParamContractCode).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seedParams = new[]
        {
            new ParamContractElement
            {
                ParamContractCode = "CONTRACTNO",
                ParamContractName = "ContractNo",
                ParamContractType = "CONTRACTNO",
                ParamContractDes = "Số hợp đồng",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            },
            new ParamContractElement
            {
                ParamContractCode = "CONTRACTDATEUTC",
                ParamContractName = "ContractDateUTC",
                ParamContractType = "CONTRACTDATE",
                ParamContractDes = "Ngày hợp đồng",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            },
            new ParamContractElement
            {
                ParamContractCode = "2_NAME",
                ParamContractName = "CustomerName",
                ParamContractType = "TEXT",
                ParamContractDes = "Tên khách hàng Bên B",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            },
            new ParamContractElement
            {
                ParamContractCode = "2_MST",
                ParamContractName = "MST",
                ParamContractType = "TEXT",
                ParamContractDes = "Mã số thuế Bên B",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            }
        };
        var toAddParams = seedParams.Where(x => !existingParamCodes.Contains(x.ParamContractCode)).ToList();
        if (toAddParams.Count > 0)
        {
            db.ParamContractElements.AddRange(toAddParams);
            await db.SaveChangesAsync();
        }

        // 5. ContractTBodyRecords, ContractElementPdfConfigs, ContractPdfMultiRows
        if (!await db.ContractTBodyRecords.AnyAsync())
        {
            db.ContractTBodyRecords.Add(new ContractTBodyRecord
            {
                ContractCode = cCode,
                TContractBody = "<p>CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM — Hợp đồng điện tử mẫu lô multi</p>",
                ContractFileName = $"{cCode}.pdf",
                ContractFilePath = $"/uploads/contracts/{cCode}.pdf",
                FlagIsFilePath = true,
                FlagContractAvailable = true,
                LogLUDTimeUTC = now,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.ContractElementPdfConfigs.AnyAsync())
        {
            db.ContractElementPdfConfigs.AddRange(
                new ContractElementPdfConfig
                {
                    ContractCode = cCode,
                    ElementID = "SIG_PARTY_B_1",
                    PartyCode = "PARTY_B",
                    UserCodeSysSign = "USR-B-01",
                    ElementType = "ELECTRONIC",
                    PageWidth = 794m,
                    PageHeight = 1123m,
                    ElementJson = "{\"ElementID\":\"SIG_PARTY_B_1\",\"ElementType\":\"ELECTRONIC\",\"PartyCode\":\"PARTY_B\",\"PageIdx\":1,\"ElementX\":420,\"ElementY\":680,\"ElementWidth\":180,\"ElementHeight\":65}",
                    FontSize1 = 12,
                    FontSize2 = 11,
                    SignFrom = "WEB",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ContractElementPdfConfig
                {
                    ContractCode = cCode,
                    ElementID = "CONTRACTDATE",
                    PartyCode = "PARTY_A",
                    ElementType = "CONTRACTDATE",
                    ParamContractCode = "CONTRACTDATEUTC",
                    PageWidth = 794m,
                    PageHeight = 1123m,
                    ElementJson = "{\"ElementID\":\"CONTRACTDATE\",\"ElementType\":\"CONTRACTDATE\",\"ParamContractCode\":\"CONTRACTDATEUTC\",\"PageIdx\":1,\"ElementX\":120,\"ElementY\":140,\"ElementWidth\":160,\"ElementHeight\":28}",
                    FontSize1 = 12,
                    FontSize2 = 11,
                    SignFrom = "WEB",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.ContractPdfMultiRows.AnyAsync())
        {
            var batchGuid = firstContract?.BatchGuid ?? "BATCH-DEMO-W5";
            db.ContractPdfMultiRows.AddRange(
                new ContractPdfMultiRow
                {
                    BatchGuid = batchGuid,
                    ContractCode = cCode,
                    RowIdx = 0,
                    CustomerCodeSys = "KH001",
                    PartyCode = "PARTY_B",
                    UserNameSign = "Trần Thị Bình",
                    UserEmail = "doitac1@example.com",
                    ParamsJson = "[{\"key\":\"CONTRACTNO\",\"value\":\"HD-MULTI-001\"},{\"key\":\"2_NAME\",\"value\":\"Công ty TNHH Đối Tác 1\"},{\"key\":\"2_MST\",\"value\":\"0101234567\"}]",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new ContractPdfMultiRow
                {
                    BatchGuid = batchGuid,
                    ContractCode = cCode,
                    RowIdx = 1,
                    CustomerCodeSys = "KH002",
                    PartyCode = "PARTY_B",
                    UserNameSign = "Lê Văn Cường",
                    UserEmail = "doitac2@example.com",
                    ParamsJson = "[{\"key\":\"CONTRACTNO\",\"value\":\"HD-MULTI-002\"},{\"key\":\"2_NAME\",\"value\":\"Công ty CP Đối Tác 2\"},{\"key\":\"2_MST\",\"value\":\"0107654321\"}]",
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 6. UserSignatureTemplates (Template.cshtml)
        if (!await db.UserSignatureTemplates.AnyAsync())
        {
            db.UserSignatureTemplates.AddRange(
                new UserSignatureTemplate
                {
                    TemplateCode = "SIG_ELECTRONIC_DEFAULT",
                    UserCode = "admin@vinacore.vn",
                    FullName = "Nguyễn Văn An",
                    Position = "Giám đốc",
                    WorkUnit = "Công ty Cổ phần Công nghệ QContract",
                    Email = "admin@vinacore.vn",
                    ElementType = "ELECTRONIC",
                    SignByText = "Nguyễn Văn An",
                    ElementName = "Chữ ký điện tử Bên A",
                    FlagDefault = true,
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new UserSignatureTemplate
                {
                    TemplateCode = "SIG_DIGITAL_DEFAULT",
                    UserCode = "admin@vinacore.vn",
                    FullName = "CÔNG TY CỔ PHẦN CÔNG NGHỆ QCONTRACT",
                    Position = "Đại diện pháp luật",
                    WorkUnit = "MST: 0106024600",
                    Email = "ca@vinacore.vn",
                    ElementType = "DIGITAL",
                    SignByText = "CÔNG TY CỔ PHẦN CÔNG NGHỆ QCONTRACT",
                    ElementName = "Chữ ký số CKS",
                    FlagDefault = false,
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 7. IdealerSurveyConfigs (4 đại lý Hyundai trong Web.config V10)
        if (!await db.IdealerSurveyConfigs.AnyAsync())
        {
            db.IdealerSurveyConfigs.AddRange(
                new IdealerSurveyConfig
                {
                    DealerCode = "DONGANH",
                    ActionName = "IdealerDongAnhSurvey",
                    DealerName = "Hyundai Đông Anh",
                    AppSettingKey = "OS_Idealer_DongAnh_Survey_Domain",
                    SurveyDomainUrl = "http://khaosat.hyundai-donganh.vn/",
                    FlagAutoRedirect = false,
                    FlagActive = true,
                    Description = "Khảo sát khách hàng đại lý Hyundai Đông Anh (Igoss/Views/Idealer/IdealerDongAnhSurvey.cshtml)",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new IdealerSurveyConfig
                {
                    DealerCode = "HAIPHONG",
                    ActionName = "IdealerHaiPhongSurvey",
                    DealerName = "Hyundai Hải Phòng",
                    AppSettingKey = "OS_Idealer_HaiPhong_Survey_Domain",
                    SurveyDomainUrl = "http://khaosat.hyundaihaiphong.vn/",
                    FlagAutoRedirect = false,
                    FlagActive = true,
                    Description = "Khảo sát khách hàng đại lý Hyundai Hải Phòng (Igoss/Views/Idealer/IdealerHaiPhongSurvey.cshtml)",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new IdealerSurveyConfig
                {
                    DealerCode = "LAMKINH",
                    ActionName = "IdealerLamKinhSurvey",
                    DealerName = "Hyundai Lam Kinh",
                    AppSettingKey = "OS_Idealer_LamKinh_Survey_Domain",
                    SurveyDomainUrl = "http://khaosat.hyundai-lamkinh.vn/",
                    FlagAutoRedirect = false,
                    FlagActive = true,
                    Description = "Khảo sát khách hàng đại lý Hyundai Lam Kinh (Igoss/Views/Idealer/IdealerLamKinhSurvey.cshtml)",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new IdealerSurveyConfig
                {
                    DealerCode = "NINHBINH",
                    ActionName = "IdealerNinhBinhSurvey",
                    DealerName = "Hyundai Ninh Bình",
                    AppSettingKey = "OS_Idealer_NinhBinh_Survey_Domain",
                    SurveyDomainUrl = "http://khaosat.hyundai-ninhbinh.vn/",
                    FlagAutoRedirect = false,
                    FlagActive = true,
                    Description = "Khảo sát khách hàng đại lý Hyundai Ninh Bình (Igoss/Views/Idealer/IdealerNinhBinhSurvey.cshtml)",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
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
            CREATE TABLE IF NOT EXISTS "ProductVariantExtensions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProductVariantExtensions" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "ProductCode" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "ClientDelType" TEXT NULL,
                "DTimeUsed" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ProductVariantExtensions_OrgId_ProductCode" ON "ProductVariantExtensions" ("OrgId", "ProductCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractPartyExtendedInfos" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractPartyExtendedInfos" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractPartyId" INTEGER NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "NetworkID" TEXT NULL,
                "NetworkIDParty" TEXT NULL,
                "OrgIDParty" TEXT NULL,
                "PartyName" TEXT NULL,
                "UserCodeSign" TEXT NULL,
                "UserNameSign" TEXT NULL,
                "SignDateUTC" TEXT NULL,
                "SignBy" TEXT NULL,
                "SignPosition" TEXT NULL,
                "ContractFinishReasonCode" TEXT NULL,
                "ContractFinishReasonName" TEXT NULL,
                "ContractFinishReasonFilePath" TEXT NULL,
                "FinishFileDesc" TEXT NULL,
                "FinishDescription" TEXT NULL,
                "FinishedDate" TEXT NULL,
                "FinishedDTimeUTC" TEXT NULL,
                "FinishedBy" TEXT NULL,
                "CancelDTimeUTC" TEXT NULL,
                "CancelBy" TEXT NULL,
                "EmailSend" TEXT NULL,
                "SendEmailDTimeUTC" TEXT NULL,
                "SendEmailBy" TEXT NULL,
                "ContractType" TEXT NULL,
                "ContractTypeName" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "FlagCreatePartnerSignFirst" INTEGER NOT NULL DEFAULT 0,
                "ContractFileSpec" TEXT NULL,
                "ContractFileName" TEXT NULL,
                "ContractFinishReasonFilePathVersion" TEXT NULL,
                "ContractFileRef" TEXT NULL,
                "ContractFileRefName" TEXT NULL,
                "ContractFileVersion" TEXT NULL,
                "CTSPath" TEXT NULL,
                "InfoToken" TEXT NULL,
                "FlagCheckPageSign" INTEGER NOT NULL DEFAULT 0,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContractPartyExtendedInfos_OrgId_ContractPartyId" ON "ContractPartyExtendedInfos" ("OrgId", "ContractPartyId");
            CREATE INDEX IF NOT EXISTS "IX_ContractPartyExtendedInfos_OrgId_ContractCode_PartyCode" ON "ContractPartyExtendedInfos" ("OrgId", "ContractCode", "PartyCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractPartyUsers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractPartyUsers" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NOT NULL DEFAULT '',
                "UserCodeSysSign" TEXT NOT NULL DEFAULT '',
                "Idx" INTEGER NOT NULL DEFAULT 1,
                "UserCodeSign" TEXT NULL,
                "UserToken" TEXT NULL,
                "UserNameSign" TEXT NOT NULL DEFAULT '',
                "UserEmail" TEXT NULL,
                "UserPhone" TEXT NULL,
                "UserZalo" TEXT NULL,
                "UserSignSatus" TEXT NOT NULL DEFAULT 'PENDING',
                "ConfirmDTimeUTC" TEXT NULL,
                "ConfirmBy" TEXT NULL,
                "SendDateUTC" TEXT NULL,
                "SignDetailJson" TEXT NULL,
                "SendBy" TEXT NULL,
                "FlagSendUser" INTEGER NOT NULL DEFAULT 0,
                "AccessKey" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContractPartyUsers_OrgId_ContractCode_PartyCode_UserCodeSysSign" ON "ContractPartyUsers" ("OrgId", "ContractCode", "PartyCode", "UserCodeSysSign");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ParamContractElements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ParamContractElements" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ParamContractCode" TEXT NOT NULL DEFAULT '',
                "ParamContractName" TEXT NOT NULL DEFAULT '',
                "ParamContractType" TEXT NOT NULL DEFAULT 'TEXT',
                "ParamContractDes" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LUBy" TEXT NULL,
                "UpdatedAt" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ParamContractElements_OrgId_ParamContractCode" ON "ParamContractElements" ("OrgId", "ParamContractCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractTBodyRecords" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractTBodyRecords" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "TContractBody" TEXT NULL,
                "ContractFileSpec" TEXT NULL,
                "ContractFilePath" TEXT NULL,
                "ContractFileName" TEXT NULL,
                "FlagIsFilePath" INTEGER NOT NULL DEFAULT 1,
                "FlagContractAvailable" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContractTBodyRecords_OrgId_ContractCode" ON "ContractTBodyRecords" ("OrgId", "ContractCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractElementPdfConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractElementPdfConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "ElementID" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NULL,
                "UserCodeSysSign" TEXT NULL,
                "ElementType" TEXT NOT NULL DEFAULT 'ELECTRONIC',
                "ParamContractCode" TEXT NULL,
                "PageWidth" TEXT NOT NULL DEFAULT '794',
                "PageHeight" TEXT NOT NULL DEFAULT '1123',
                "ElementImageSpec" TEXT NULL,
                "ElementImageName" TEXT NULL,
                "ElementJson" TEXT NULL,
                "FlagIsFilePath" INTEGER NOT NULL DEFAULT 0,
                "FontSize1" INTEGER NOT NULL DEFAULT 12,
                "FontSize2" INTEGER NOT NULL DEFAULT 11,
                "ElementOpSys" TEXT NULL,
                "ElementBrowser" TEXT NULL,
                "SignFrom" TEXT NULL,
                "ElementIP" TEXT NULL,
                "InfoToken" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContractElementPdfConfigs_OrgId_ContractCode_ElementID" ON "ContractElementPdfConfigs" ("OrgId", "ContractCode", "ElementID");
            """,
            """
            CREATE TABLE IF NOT EXISTS "ContractPdfMultiRows" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContractPdfMultiRows" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "BatchGuid" TEXT NOT NULL DEFAULT '',
                "ContractCode" TEXT NOT NULL DEFAULT '',
                "RowIdx" INTEGER NOT NULL DEFAULT 0,
                "CustomerCodeSys" TEXT NOT NULL DEFAULT '',
                "PartyCode" TEXT NULL,
                "UserNameSign" TEXT NULL,
                "UserEmail" TEXT NULL,
                "ParamsJson" TEXT NOT NULL DEFAULT '[]',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_ContractPdfMultiRows_OrgId_BatchGuid_RowIdx" ON "ContractPdfMultiRows" ("OrgId", "BatchGuid", "RowIdx");
            """,
            """
            CREATE TABLE IF NOT EXISTS "UserSignatureTemplates" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_UserSignatureTemplates" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "TemplateCode" TEXT NOT NULL DEFAULT '',
                "UserCode" TEXT NOT NULL DEFAULT '',
                "FullName" TEXT NOT NULL DEFAULT '',
                "Position" TEXT NULL,
                "WorkUnit" TEXT NULL,
                "Email" TEXT NULL,
                "ElementType" TEXT NOT NULL DEFAULT 'ELECTRONIC',
                "SignatureImageBase64" TEXT NULL,
                "SignByText" TEXT NULL,
                "ElementName" TEXT NULL,
                "FlagDefault" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_UserSignatureTemplates_OrgId_TemplateCode" ON "UserSignatureTemplates" ("OrgId", "TemplateCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "IdealerSurveyConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_IdealerSurveyConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "DealerCode" TEXT NOT NULL DEFAULT '',
                "ActionName" TEXT NOT NULL DEFAULT '',
                "DealerName" TEXT NOT NULL DEFAULT '',
                "AppSettingKey" TEXT NOT NULL DEFAULT '',
                "SurveyDomainUrl" TEXT NOT NULL DEFAULT '',
                "FlagAutoRedirect" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "Description" TEXT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_IdealerSurveyConfigs_OrgId_DealerCode" ON "IdealerSurveyConfigs" ("OrgId", "DealerCode");
            """,
            """
            CREATE TABLE IF NOT EXISTS "IdealerSurveyDispatchLogs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_IdealerSurveyDispatchLogs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "DealerCode" TEXT NOT NULL DEFAULT '',
                "SurveyId" TEXT NOT NULL DEFAULT '',
                "ContractCode" TEXT NULL,
                "CustomerCodeSys" TEXT NULL,
                "CustomerName" TEXT NULL,
                "PhoneNo" TEXT NULL,
                "Email" TEXT NULL,
                "RedirectUrl" TEXT NOT NULL DEFAULT '',
                "SurveyStatus" TEXT NOT NULL DEFAULT 'READY',
                "Note" TEXT NULL,
                "CreateBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_IdealerSurveyDispatchLogs_OrgId_DealerCode_CreatedAt" ON "IdealerSurveyDispatchLogs" ("OrgId", "DealerCode", "CreatedAt");
            """
        };

        foreach (var ddl in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

        // Bổ sung cột hợp nhất ParamContractElements nếu DB đã tồn tại trước merge
        var existingParamCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var pcmd = conn.CreateCommand())
        {
            pcmd.CommandText = "PRAGMA table_info(\"ParamContractElements\");";
            await using var rdr = await pcmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync()) existingParamCols.Add(rdr.GetString(1));
        }
        foreach (var (col, typ) in new[] { ("LUBy", "TEXT"), ("UpdatedAt", "TEXT"), ("LogLUDTimeUTC", "TEXT"), ("LogLUBy", "TEXT") })
        {
            if (existingParamCols.Count > 0 && !existingParamCols.Contains(col))
            {
                await using var acmd = conn.CreateCommand();
                acmd.CommandText = $"ALTER TABLE \"ParamContractElements\" ADD COLUMN \"{col}\" {typ};";
                await acmd.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"ProductVariantExtensions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductId\" integer NOT NULL, \"ProductCode\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"ClientDelType\" text NULL, \"DTimeUsed\" timestamp NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProductVariantExtensions_OrgId_ProductCode\" ON minicontract.\"ProductVariantExtensions\" (\"OrgId\", \"ProductCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractPartyExtendedInfos\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractPartyId\" integer NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"PartyCode\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"NetworkID\" text NULL, \"NetworkIDParty\" text NULL, \"OrgIDParty\" text NULL, \"PartyName\" text NULL, \"UserCodeSign\" text NULL, \"UserNameSign\" text NULL, \"SignDateUTC\" timestamp NULL, \"SignBy\" text NULL, \"SignPosition\" text NULL, \"ContractFinishReasonCode\" text NULL, \"ContractFinishReasonName\" text NULL, \"ContractFinishReasonFilePath\" text NULL, \"FinishFileDesc\" text NULL, \"FinishDescription\" text NULL, \"FinishedDate\" timestamp NULL, \"FinishedDTimeUTC\" timestamp NULL, \"FinishedBy\" text NULL, \"CancelDTimeUTC\" timestamp NULL, \"CancelBy\" text NULL, \"EmailSend\" text NULL, \"SendEmailDTimeUTC\" timestamp NULL, \"SendEmailBy\" text NULL, \"ContractType\" text NULL, \"ContractTypeName\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"FlagCreatePartnerSignFirst\" boolean NOT NULL DEFAULT false, \"ContractFileSpec\" text NULL, \"ContractFileName\" text NULL, \"ContractFinishReasonFilePathVersion\" text NULL, \"ContractFileRef\" text NULL, \"ContractFileRefName\" text NULL, \"ContractFileVersion\" text NULL, \"CTSPath\" text NULL, \"InfoToken\" text NULL, \"FlagCheckPageSign\" boolean NOT NULL DEFAULT false, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractPartyExtendedInfos_OrgId_ContractPartyId\" ON minicontract.\"ContractPartyExtendedInfos\" (\"OrgId\", \"ContractPartyId\")",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractPartyExtendedInfos_OrgId_ContractCode_PartyCode\" ON minicontract.\"ContractPartyExtendedInfos\" (\"OrgId\", \"ContractCode\", \"PartyCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractPartyUsers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"PartyCode\" text NOT NULL DEFAULT '', \"UserCodeSysSign\" text NOT NULL DEFAULT '', \"Idx\" integer NOT NULL DEFAULT 1, \"UserCodeSign\" text NULL, \"UserToken\" text NULL, \"UserNameSign\" text NOT NULL DEFAULT '', \"UserEmail\" text NULL, \"UserPhone\" text NULL, \"UserZalo\" text NULL, \"UserSignSatus\" text NOT NULL DEFAULT 'PENDING', \"ConfirmDTimeUTC\" timestamp NULL, \"ConfirmBy\" text NULL, \"SendDateUTC\" timestamp NULL, \"SignDetailJson\" text NULL, \"SendBy\" text NULL, \"FlagSendUser\" boolean NOT NULL DEFAULT false, \"AccessKey\" text NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractPartyUsers_OrgId_ContractCode_PartyCode_UserCodeSysSign\" ON minicontract.\"ContractPartyUsers\" (\"OrgId\", \"ContractCode\", \"PartyCode\", \"UserCodeSysSign\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ParamContractElements\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ParamContractCode\" text NOT NULL DEFAULT '', \"ParamContractName\" text NOT NULL DEFAULT '', \"ParamContractType\" text NOT NULL DEFAULT 'TEXT', \"ParamContractDes\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LUBy\" text NULL, \"UpdatedAt\" timestamp NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ParamContractElements_OrgId_ParamContractCode\" ON minicontract.\"ParamContractElements\" (\"OrgId\", \"ParamContractCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractTBodyRecords\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"TContractBody\" text NULL, \"ContractFileSpec\" text NULL, \"ContractFilePath\" text NULL, \"ContractFileName\" text NULL, \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, \"FlagContractAvailable\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractTBodyRecords_OrgId_ContractCode\" ON minicontract.\"ContractTBodyRecords\" (\"OrgId\", \"ContractCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractElementPdfConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ContractCode\" text NOT NULL DEFAULT '', \"ElementID\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"UserCodeSysSign\" text NULL, \"ElementType\" text NOT NULL DEFAULT 'ELECTRONIC', \"ParamContractCode\" text NULL, \"PageWidth\" numeric(10,2) NOT NULL DEFAULT 794, \"PageHeight\" numeric(10,2) NOT NULL DEFAULT 1123, \"ElementImageSpec\" text NULL, \"ElementImageName\" text NULL, \"ElementJson\" text NULL, \"FlagIsFilePath\" boolean NOT NULL DEFAULT false, \"FontSize1\" integer NOT NULL DEFAULT 12, \"FontSize2\" integer NOT NULL DEFAULT 11, \"ElementOpSys\" text NULL, \"ElementBrowser\" text NULL, \"SignFrom\" text NULL, \"ElementIP\" text NULL, \"InfoToken\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ContractElementPdfConfigs_OrgId_ContractCode_ElementID\" ON minicontract.\"ContractElementPdfConfigs\" (\"OrgId\", \"ContractCode\", \"ElementID\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ContractPdfMultiRows\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"BatchGuid\" text NOT NULL DEFAULT '', \"ContractCode\" text NOT NULL DEFAULT '', \"RowIdx\" integer NOT NULL DEFAULT 0, \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"PartyCode\" text NULL, \"UserNameSign\" text NULL, \"UserEmail\" text NULL, \"ParamsJson\" text NOT NULL DEFAULT '[]', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_ContractPdfMultiRows_OrgId_BatchGuid_RowIdx\" ON minicontract.\"ContractPdfMultiRows\" (\"OrgId\", \"BatchGuid\", \"RowIdx\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"UserSignatureTemplates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TemplateCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"FullName\" text NOT NULL DEFAULT '', \"Position\" text NULL, \"WorkUnit\" text NULL, \"Email\" text NULL, \"ElementType\" text NOT NULL DEFAULT 'ELECTRONIC', \"SignatureImageBase64\" text NULL, \"SignByText\" text NULL, \"ElementName\" text NULL, \"FlagDefault\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_UserSignatureTemplates_OrgId_TemplateCode\" ON minicontract.\"UserSignatureTemplates\" (\"OrgId\", \"TemplateCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"IdealerSurveyConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DealerCode\" text NOT NULL DEFAULT '', \"ActionName\" text NOT NULL DEFAULT '', \"DealerName\" text NOT NULL DEFAULT '', \"AppSettingKey\" text NOT NULL DEFAULT '', \"SurveyDomainUrl\" text NOT NULL DEFAULT '', \"FlagAutoRedirect\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Description\" text NULL, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_IdealerSurveyConfigs_OrgId_DealerCode\" ON minicontract.\"IdealerSurveyConfigs\" (\"OrgId\", \"DealerCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"IdealerSurveyDispatchLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DealerCode\" text NOT NULL DEFAULT '', \"SurveyId\" text NOT NULL DEFAULT '', \"ContractCode\" text NULL, \"CustomerCodeSys\" text NULL, \"CustomerName\" text NULL, \"PhoneNo\" text NULL, \"Email\" text NULL, \"RedirectUrl\" text NOT NULL DEFAULT '', \"SurveyStatus\" text NOT NULL DEFAULT 'READY', \"Note\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_IdealerSurveyDispatchLogs_OrgId_DealerCode_CreatedAt\" ON minicontract.\"IdealerSurveyDispatchLogs\" (\"OrgId\", \"DealerCode\", \"CreatedAt\")"
        };
        var tables = new[]
        {
            "ProductVariantExtensions", "ContractPartyExtendedInfos", "ContractPartyUsers",
            "ParamContractElements", "ContractTBodyRecords", "ContractElementPdfConfigs",
            "ContractPdfMultiRows", "UserSignatureTemplates", "IdealerSurveyConfigs", "IdealerSurveyDispatchLogs"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("W5 DDL: " + ex.Message); }
    }
}
