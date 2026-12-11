using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Kiểm thử xuất Excel (.xlsx qua ClosedXML) và xuất/in PDF (.pdf qua PdfSharpCore) cho MiniContract.
/// </summary>
public class ContractExportTests
{
    private static async Task<(
        AppDbContext db,
        ContractService contractSvc,
        ContractExportService exportSvc,
        CustomerService customerSvc,
        TempContractService tempSvc,
        SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        var contractSvc = new ContractService(db, new SignatureService(), new OtpService());
        var exportSvc = new ContractExportService(db, contractSvc);
        return (db, contractSvc, exportSvc, new CustomerService(db), new TempContractService(db), conn);
    }

    private static void AssertPdfMagic(byte[] bytes)
    {
        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 100, "PDF output must not be empty.");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    private static void AssertXlsxMagic(byte[] bytes)
    {
        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 100, "XLSX output must not be empty.");
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);
    }

    [Fact]
    public async Task ExportExcel_ProducesValidMultiSheetWorkbook_WithRealDataAndTealFrozenHeader()
    {
        var (db, contractSvc, exportSvc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract
                {
                    Title = "Hợp đồng kiểm thử xuất Excel",
                    ContractNo = "HD-XLSX-2026-001",
                    Value = 250_000_000m,
                    CurrencyCode = "VND",
                    Body = "Nội dung hợp đồng kiểm thử Excel."
                },
                [
                    new ContractParty { Name = "Công ty Alpha", PartyCode = "PARTY_A", Role = PartyRole.PartyA, TaxCode = "0101234567", Email = "a@alpha.example" },
                    new ContractParty { Name = "Công ty Beta", PartyCode = "PARTY_B", Role = PartyRole.PartyB, TaxCode = "0309876543", Email = "b@beta.example" }
                ]);

            await contractSvc.SendAsync(id);
            var created = await contractSvc.GetAsync(id);
            Assert.NotNull(created);
            var (signedOk, _) = await contractSvc.SignCksAsync(id, created!.Parties[0].Id);
            Assert.True(signedOk);

            var bytes = await exportSvc.ExportContractsExcelAsync(new ContractSearchFilter());
            AssertXlsxMagic(bytes);

            using var ms = new MemoryStream(bytes);
            using var wb = new XLWorkbook(ms);

            Assert.Equal(3, wb.Worksheets.Count);
            Assert.True(wb.TryGetWorksheet("HopDong", out var wsContracts));
            Assert.True(wb.TryGetWorksheet("BenKyVaTrangThai", out var wsParties));
            Assert.True(wb.TryGetWorksheet("AuditLog", out var wsAudit));

            foreach (var ws in new[] { wsContracts, wsParties, wsAudit })
            {
                Assert.Equal(1, ws.SheetView.SplitRow);
                Assert.Equal(XLColor.FromHtml("#0F766E"), ws.Cell(1, 1).Style.Fill.BackgroundColor);
                Assert.Equal(XLColor.White, ws.Cell(1, 1).Style.Font.FontColor);
                Assert.True(ws.Cell(1, 1).Style.Font.Bold);
                Assert.True(ws.Column(1).Width > 0);
            }

            var contractCodes = wsContracts.Column(2).CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains(created.Code, contractCodes);

            var partyNames = wsParties.Column(8).CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains("Công ty Alpha", partyNames);
            Assert.Contains("Công ty Beta", partyNames);

            var auditEvents = wsAudit.Column(4).CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains("Chữ ký điện tử", auditEvents);
        }
    }

    [Fact]
    public async Task ExportSummaryPdf_And_PerContractPdf_ReturnValidPdfMagicBytes()
    {
        var (db, contractSvc, exportSvc, customerSvc, tempSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract
                {
                    Title = "Hợp đồng kiểm thử PDF tiếng Việt",
                    ContractNo = "HD-PDF-2026-009",
                    Value = 180_000_000m,
                    CurrencyCode = "VND",
                    Body = "Điều 1: Thỏa thuận cung cấp dịch vụ điện tử."
                },
                [
                    new ContractParty { Name = "Bên A Kiểm Thử", Role = PartyRole.PartyA },
                    new ContractParty { Name = "Bên B Kiểm Thử", Role = PartyRole.PartyB }
                ]);

            var summaryPdf = await exportSvc.ExportContractsPdfAsync(new ContractSearchFilter());
            AssertPdfMagic(summaryPdf);

            var ctrl = new ApiV1ExportController(exportSvc);
            var actionResult = await ctrl.ExportSingleContractPdf(id);
            var fileResult = Assert.IsType<FileContentResult>(actionResult);
            Assert.Equal("application/pdf", fileResult.ContentType);
            AssertPdfMagic(fileResult.FileContents);
        }
    }

    [Fact]
    public async Task HttpEndpoints_ExportExcel_SummaryPdf_And_ContractPdf_ReturnRealDocuments()
    {
        var (db, contractSvc, exportSvc, customerSvc, tempSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var contract = await db.Contracts.OrderBy(c => c.Id).FirstAsync();

            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ApiV1ExportController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddSingleton(db);
            builder.Services.AddScoped<IContractService>(_ => contractSvc);
            builder.Services.AddScoped<IContractExportService>(_ => exportSvc);
            builder.Services.AddScoped<ICustomerService>(_ => customerSvc);
            builder.Services.AddScoped<ITempContractService>(_ => tempSvc);
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1ExportController).Assembly);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new System.Net.CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };

            // Chưa đăng nhập -> 401
            var unauth = await client.GetAsync("/api/v1/export/contracts.xlsx");
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, unauth.StatusCode);

            // Đăng nhập tài khoản nội bộ
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();

            // 1. GET /api/v1/export/contracts.xlsx
            var xlsxRes = await client.GetAsync("/api/v1/export/contracts.xlsx");
            xlsxRes.EnsureSuccessStatusCode();
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsxRes.Content.Headers.ContentType?.MediaType);
            var xlsxBytes = await xlsxRes.Content.ReadAsByteArrayAsync();
            AssertXlsxMagic(xlsxBytes);
            using (var ms = new MemoryStream(xlsxBytes))
            using (var wb = new XLWorkbook(ms))
            {
                Assert.True(wb.Worksheets.Contains("HopDong"));
                Assert.True(wb.Worksheets.Contains("BenKyVaTrangThai"));
                Assert.True(wb.Worksheets.Contains("AuditLog"));
            }

            // 2. GET /api/v1/export/contracts.pdf
            var pdfRes = await client.GetAsync("/api/v1/export/contracts.pdf");
            pdfRes.EnsureSuccessStatusCode();
            Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            AssertPdfMagic(pdfBytes);

            // 3. GET /Contract/Pdf/{id}
            var singlePdfRes = await client.GetAsync($"/Contract/Pdf/{contract.Id}");
            singlePdfRes.EnsureSuccessStatusCode();
            Assert.Equal("application/pdf", singlePdfRes.Content.Headers.ContentType?.MediaType);
            var singlePdfBytes = await singlePdfRes.Content.ReadAsByteArrayAsync();
            AssertPdfMagic(singlePdfBytes);

            await app.StopAsync();
        }
    }
}
