using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Kiểm thử tích hợp cho MasterCatalogController (16+ bảng Master QContract),
/// Xuất bảng phổ quát Excel (.xlsx) &amp; PDF (.pdf), và độ phủ 110 màn hình 1:1.
/// </summary>
public class MasterCatalogAndScreensTests
{
    private static async Task<(AppDbContext db, MasterCatalogController masterCtrl, ApiV1ExportController exportCtrl, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        var contractSvc = new ContractService(db, new SignatureService(), new OtpService());
        var exportSvc = new ContractExportService(db, contractSvc);
        return (db, new MasterCatalogController(db), new ApiV1ExportController(exportSvc), conn);
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonElement ToJson(IActionResult res)
    {
        var ok = Assert.IsType<OkObjectResult>(res);
        var json = JsonSerializer.Serialize(ok.Value, WebJson);
        return JsonDocument.Parse(json).RootElement;
    }

    [Fact]
    public async Task AllMasterTables_AreSeededIdempotently_AndSummaryReflectsRealCounts()
    {
        var (db, masterCtrl, _, conn) = await NewEnvAsync();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var summary = ToJson(await masterCtrl.CatalogSummary());
            Assert.True(summary.GetProperty("channels").GetInt32() >= 6);
            Assert.True(summary.GetProperty("contractTypes").GetInt32() >= 8);
            Assert.True(summary.GetProperty("customers").GetInt32() >= 12);
            Assert.True(summary.GetProperty("finishedContractReasons").GetInt32() >= 2);
            Assert.True(summary.GetProperty("products").GetInt32() >= 4);
            Assert.True(summary.GetProperty("productBoms").GetInt32() >= 1);
            Assert.True(summary.GetProperty("orderPos").GetInt32() >= 2);
            Assert.True(summary.GetProperty("submissionForms").GetInt32() >= 7);
            Assert.True(summary.GetProperty("columnConfigGroups").GetInt32() >= 2);
            Assert.True(summary.GetProperty("areas").GetInt32() >= 2);
            Assert.True(summary.GetProperty("provinces").GetInt32() >= 2);
            Assert.True(summary.GetProperty("districts").GetInt32() >= 2);
            Assert.True(summary.GetProperty("wards").GetInt32() >= 2);
            Assert.True(summary.GetProperty("customerGroups").GetInt32() >= 2);
            Assert.True(summary.GetProperty("customerSources").GetInt32() >= 2);
            Assert.True(summary.GetProperty("govIdTypes").GetInt32() >= 2);
            Assert.True(summary.GetProperty("sysGroups").GetInt32() >= 2);
            Assert.True(summary.GetProperty("sysUsers").GetInt32() >= 2);
            Assert.True(summary.GetProperty("sysAccess").GetInt32() >= 2);
            Assert.True(summary.GetProperty("userNotifyMaps").GetInt32() >= 2);
            Assert.True(summary.GetProperty("orgBranches").GetInt32() >= 1);
            Assert.True(summary.GetProperty("paramElements").GetInt32() >= 4);
        }
    }

    [Fact]
    public async Task MasterCatalog_CrudEndpoints_CreateUpdateSearchDelete_PersistCorrectly()
    {
        var (_, masterCtrl, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Mst_Channel CRUD
            var chCreate = ToJson(await masterCtrl.CreateChannel(new MasterChannelDto(
                "CH-ZALO-TEST", "ZALO", "Zalo OA Kiểm thử", "Zalo OA", "OA-Test",
                "SUB-ZALO-MSG", "SUB-ZALO-ZNS-OTP", null, "APP-99", "OA-99",
                "https://zalo.example/send", true, false, true, "Test")));
            Assert.True(chCreate.GetProperty("ok").GetBoolean());

            var chList = ToJson(await masterCtrl.ListChannels("Kiểm thử", "ZALO", true, 0, 10));
            Assert.Equal(1, chList.GetProperty("totalCount").GetInt32());

            var chUpd = ToJson(await masterCtrl.UpdateChannel("CH-ZALO-TEST", new MasterChannelDto(
                null, null, "Zalo OA Kiểm thử v2", null, null, null, null, null, null, null, null, null, null, null, null)));
            Assert.Equal("Zalo OA Kiểm thử v2", chUpd.GetProperty("data").GetProperty("channelName").GetString());

            var chDel = ToJson(await masterCtrl.DeleteChannel("CH-ZALO-TEST"));
            Assert.True(chDel.GetProperty("ok").GetBoolean());

            // 2. Mst_Customer CRUD
            var cuCreate = ToJson(await masterCtrl.CreateCustomer(new MasterCustomerDto(
                "KH-TEST-99", "Công ty Kiểm thử Master", "TOCHUC", "KH-DN", "WEB", "0109998887",
                "0909123456", "test@master.vn", "Hà Nội", "01", "001", "KV-MB", "Nguyễn An", "Giám đốc",
                false, true, true)));
            var cuId = cuCreate.GetProperty("data").GetProperty("id").GetInt32();
            var cuDel = ToJson(await masterCtrl.DeleteCustomer(cuId));
            Assert.True(cuDel.GetProperty("ok").GetBoolean());

            // 3. Mst_Product + Prd_BOM + Sys_Access + Map_UserInNotifyType CRUD
            var prCreate = ToJson(await masterCtrl.CreateProduct(new MasterProductDto(
                "SP-TEST-99", "Gói Ký số Master", "SERVICE", "GRP01", null, "Gói", "10",
                100_000m, 250_000m, true, true, true, "Test")));
            var prId = prCreate.GetProperty("data").GetProperty("id").GetInt32();
            Assert.True(ToJson(await masterCtrl.DeleteProduct(prId)).GetProperty("ok").GetBoolean());

            var accCreate = ToJson(await masterCtrl.CreateSysAccess(new MasterSysAccessDto(
                "GRP_ADMIN", "OBJ_TEST_MASTER", "Màn hình kiểm thử", "MENU", true)));
            var accId = accCreate.GetProperty("data").GetProperty("id").GetInt32();
            Assert.True(ToJson(await masterCtrl.DeleteSysAccess(accId)).GetProperty("ok").GetBoolean());

            var mapCreate = ToJson(await masterCtrl.CreateUserNotifyMap(new MasterUserNotifyDto(
                "test@master.vn", "CONTRACT_SIGNED", true)));
            var mapId = mapCreate.GetProperty("data").GetProperty("id").GetInt32();
            Assert.True(ToJson(await masterCtrl.DeleteUserNotifyMap(mapId)).GetProperty("ok").GetBoolean());
        }
    }

    [Fact]
    public async Task UniversalTableExport_ExcelAndPdf_ProduceValidFiles()
    {
        var (_, _, exportCtrl, conn) = await NewEnvAsync();
        using (conn)
        {
            var req = new TableExportRequest
            {
                Title = "Danh mục Kênh gửi (Mst_Channel)",
                Subtitle = "Kiểm thử xuất bảng phổ quát",
                FileName = "Mst_Channel_Test",
                Columns =
                [
                    new TableExportColumn { Key = "channelCode", Label = "Mã kênh" },
                    new TableExportColumn { Key = "channelType", Label = "Loại kênh" },
                    new TableExportColumn { Key = "channelName", Label = "Tên kênh" },
                    new TableExportColumn { Key = "flagActive", Label = "Hoạt động" }
                ],
                Rows =
                [
                    new Dictionary<string, object?> { ["channelCode"] = "CH-EMAIL", ["channelType"] = "EMAIL", ["channelName"] = "Email Chính", ["flagActive"] = true },
                    new Dictionary<string, object?> { ["channelCode"] = "CH-ZALO", ["channelType"] = "ZALO", ["channelName"] = "Zalo OA", ["flagActive"] = false }
                ]
            };

            var xlsxResult = Assert.IsType<FileContentResult>(exportCtrl.ExportTableExcel(req));
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsxResult.ContentType);
            Assert.Equal((byte)'P', xlsxResult.FileContents[0]);
            Assert.Equal((byte)'K', xlsxResult.FileContents[1]);
            using (var ms = new MemoryStream(xlsxResult.FileContents))
            using (var wb = new XLWorkbook(ms))
            {
                var ws = wb.Worksheet(1);
                Assert.Equal("STT", ws.Cell(1, 1).GetString());
                Assert.Equal("Mã kênh", ws.Cell(1, 2).GetString());
                Assert.Equal("CH-EMAIL", ws.Cell(2, 2).GetString());
            }

            var pdfResult = Assert.IsType<FileContentResult>(exportCtrl.ExportTablePdf(req));
            Assert.Equal("application/pdf", pdfResult.ContentType);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfResult.FileContents, 0, 5));
        }
    }

    [Fact]
    public void GeneratedScreens110_MigratedToPureReactSpa_WithoutLegacyBrandingOrStaticHtml()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        Assert.False(Directory.Exists(Path.Combine(root, "wwwroot", "screens")), "Static wwwroot/screens/*.html must be removed.");
        Assert.False(Directory.Exists(Path.Combine(root, "Views")), "Legacy Razor Views/ directory must be removed.");

        var screensJs = File.ReadAllText(Path.Combine(root, "clientapp", "src", "data", "screens110.js"), Encoding.UTF8);
        Assert.Equal(104, System.Text.RegularExpressions.Regex.Matches(screensJs, "\"index\":\\s*\\d+").Count);
        Assert.DoesNotContain("/screens/", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CKFinder", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connector.aspx", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("popup.aspx", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("popups.aspx", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("standalone.aspx", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("- Copy", screensJs, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("domainColumns", screensJs);

        foreach (var file in Directory.GetFiles(Path.Combine(root, "clientapp", "src"), "*.*", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file, Encoding.UTF8);
            Assert.DoesNotContain("idocNet", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("eCore", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<iframe", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
