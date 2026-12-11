using System.IO.Compression;
using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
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
/// Kiểm thử tích hợp toàn diện cho:
/// - 2 mẫu Hợp đồng Dịch vụ Điện tử (.pdf qua PdfSharpCore + .docx OOXML) &amp; Mẫu Party Import (.xlsx) + Import thực tế
/// - ToolGenNetWork (27 Controller Provisioning): Tenant Network, Hạn mức, Phân phối Gói mẫu, Bootstrap Luồng ký &amp; Export
/// - Di trú hoàn toàn sang PdfSharpCore 1.3.65, sạch màn hình legacy/bản sao trùng &amp; 0 rò rỉ thương hiệu cũ.
/// </summary>
public class S107ClosureTests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static string ExtractDocxText(byte[] docxBytes)
    {
        using var ms = new MemoryStream(docxBytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml");
        Assert.NotNull(entry);
        using var sr = new StreamReader(entry!.Open(), Encoding.UTF8);
        return sr.ReadToEnd();
    }

    [Fact]
    public async Task ServiceContractTemplates_And_PartyImport_Work_EndToEnd_WithoutLegacyBrands()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var contract = await db.Contracts.OrderBy(c => c.Id).FirstAsync();

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ApiV1ContractTemplatesController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddSingleton(db);
            builder.Services.AddScoped<IContractTemplateService>(sp =>
                new ContractTemplateService(db, sp.GetRequiredService<ITenantContext>()));
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1ContractTemplatesController).Assembly);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new System.Net.CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();

            // 1. Catalog
            var catRes = await client.GetAsync("/api/v1/contract-templates/catalog");
            catRes.EnsureSuccessStatusCode();
            var catJson = await catRes.Content.ReadAsStringAsync();
            Assert.Contains("hddv-standard", catJson);
            Assert.Contains("hddv-enterprise", catJson);
            Assert.DoesNotContain("idocNet", catJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("eCore", catJson, StringComparison.OrdinalIgnoreCase);

            // 2. Standard & Enterprise PDF (PdfSharpCore) + DOCX (OOXML)
            foreach (var kind in new[] { "hddv-standard", "hddv-enterprise" })
            {
                var pdfRes = await client.GetAsync($"/api/v1/contract-templates/{kind}/{contract.Id}.pdf");
                pdfRes.EnsureSuccessStatusCode();
                Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);
                var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
                Assert.True(pdfBytes.Length > 1000);

                var docxRes = await client.GetAsync($"/api/v1/contract-templates/{kind}/{contract.Id}.docx");
                docxRes.EnsureSuccessStatusCode();
                Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", docxRes.Content.Headers.ContentType?.MediaType);
                var docxBytes = await docxRes.Content.ReadAsByteArrayAsync();
                Assert.Equal((byte)'P', docxBytes[0]);
                Assert.Equal((byte)'K', docxBytes[1]);

                var xmlText = ExtractDocxText(docxBytes);
                Assert.Contains("ĐIỀU 1", xmlText);
                Assert.Contains("PHỤ LỤC 01", xmlText);
                Assert.Contains("VinaCore", xmlText, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("QContract", xmlText, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("idocNet", xmlText, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("eCore", xmlText, StringComparison.OrdinalIgnoreCase);
            }

            // 3. Party Import Template XLSX + Upload Import
            var xlsxRes = await client.GetAsync("/api/v1/contract-templates/party-import-template.xlsx");
            xlsxRes.EnsureSuccessStatusCode();
            var xlsxBytes = await xlsxRes.Content.ReadAsByteArrayAsync();
            Assert.Equal((byte)'P', xlsxBytes[0]);
            Assert.Equal((byte)'K', xlsxBytes[1]);

            using (var ms = new MemoryStream(xlsxBytes))
            using (var wb = new XLWorkbook(ms))
            {
                var ws = wb.Worksheet("ImportBenKy");
                Assert.Equal("CONTRACTNO", ws.Cell(2, 1).GetString());
                Assert.Equal("2_MST", ws.Cell(2, 2).GetString());
                Assert.Equal("2_1_UserEmail", ws.Cell(2, 6).GetString());
            }

            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(xlsxBytes);
            content.Add(fileContent, "file", "party_template.xlsx");
            content.Add(new StringContent(contract.Code), "defaultContractCode");

            var impRes = await client.PostAsync("/api/v1/contract-templates/party-import", content);
            impRes.EnsureSuccessStatusCode();
            var impJson = await impRes.Content.ReadAsStringAsync();
            Assert.Contains("\"ok\":true", impJson);

            await app.StopAsync();
        }
    }

    [Fact]
    public async Task ToolGenNetwork_Provisioning_Crud_Pipeline_Pagination_And_Exports_Work()
    {
        var (db, conn) = await NewDbAsync();
        using (conn)
        {
            await Seeder.SeedAsync(db); // idempotent check
            Assert.True(await db.NetworkTenantProvisions.CountAsync() >= 16);

            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ApiV1NetworkProvisioningController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddSingleton(db);
            builder.Services.AddScoped<INetworkProvisioningService>(_ => new NetworkProvisioningService(db));
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1NetworkProvisioningController).Assembly);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new System.Net.CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();

            var ov = await client.GetAsync("/api/v1/network-provisioning/overview");
            ov.EnsureSuccessStatusCode();
            var ovJson = await ov.Content.ReadAsStringAsync();
            Assert.Contains("MstNNTController", ovJson);
            Assert.Contains("InvoicelicenseController", ovJson);
            Assert.Contains("InvoiceTempGroupController", ovJson);
            Assert.Contains("SysAccessController", ovJson);

            var paged = await client.GetAsync("/api/v1/network-provisioning/networks?page=0&pageSize=15");
            paged.EnsureSuccessStatusCode();
            var pagedJson = await paged.Content.ReadAsStringAsync();
            Assert.Contains("\"pageSize\":15", pagedJson);

            // Create new Tenant Network
            var createRes = await client.PostAsJsonAsync("/api/v1/network-provisioning/networks", new NetworkProvisionUpsertInput
            {
                NetworkID = "NET-TEST-901",
                MST = "0109911223",
                TenantName = "Công ty Kiểm thử Provisioning 901",
                AdminEmail = "admin901@test.vn",
                PackageCode = "BUSINESS-5000",
                QuotaTotal = 5000,
                AutoProvision = true
            });
            createRes.EnsureSuccessStatusCode();

            var created = await db.NetworkTenantProvisions.FirstAsync(x => x.NetworkID == "NET-TEST-901");
            Assert.Equal("ACTIVE", created.ProvisionStatus);
            Assert.Equal(5000m, created.QuotaRemain);
            Assert.True(await db.InvoiceLicenses.AnyAsync(l => l.MST == "0109911223"));
            Assert.True(await db.OrgBranches.AnyAsync(b => b.MST == "0109911223"));

            // Allocate Quota
            var qRes = await client.PostAsJsonAsync($"/api/v1/network-provisioning/networks/{created.Id}/quota", new NetworkQuotaInput
            {
                AddQuota = 2500m,
                Note = "Nâng cấp gói"
            });
            qRes.EnsureSuccessStatusCode();
            await db.Entry(created).ReloadAsync();
            Assert.Equal(7500m, created.QuotaTotal);

            // Distribute templates & Bootstrap workflow
            var tRes = await client.PostAsJsonAsync($"/api/v1/network-provisioning/networks/{created.Id}/templates", new NetworkTemplateSyncInput
            {
                TemplateBundleCode = "BUNDLE-HDDV-ENT",
                SeqPrefix = "T901-",
                SeqLength = 5
            });
            tRes.EnsureSuccessStatusCode();

            var wfRes = await client.PostAsJsonAsync($"/api/v1/network-provisioning/networks/{created.Id}/workflow-bootstrap", new NetworkWorkflowBootstrapInput
            {
                SigningMode = "PARALLEL",
                DefaultSignType = "REMOTE"
            });
            wfRes.EnsureSuccessStatusCode();

            // Export Excel & PDF
            var exRes = await client.GetAsync("/api/v1/network-provisioning/export.xlsx");
            exRes.EnsureSuccessStatusCode();
            var exBytes = await exRes.Content.ReadAsByteArrayAsync();
            Assert.Equal((byte)'P', exBytes[0]);
            Assert.Equal((byte)'K', exBytes[1]);

            var pdfRes = await client.GetAsync("/api/v1/network-provisioning/export.pdf");
            pdfRes.EnsureSuccessStatusCode();
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

            await app.StopAsync();
        }
    }

    [Fact]
    public void RepositoryHygiene_NoQuestPdf_NoLegacyBrand_NoStaticHtmlOrRazor()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var csproj = File.ReadAllText(Path.Combine(root, "MiniContract.csproj"), Encoding.UTF8);
        Assert.DoesNotContain("QuestPDF", csproj, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PdfSharpCore", csproj, StringComparison.OrdinalIgnoreCase);

        var dockerfile = File.ReadAllText(Path.Combine(root, "Dockerfile"), Encoding.UTF8);
        Assert.Contains("DOTNET_PROCESSOR_COUNT=1", dockerfile);
        Assert.Contains("DOTNET_GCServer=0", dockerfile);
        Assert.Contains("DOTNET_GCHeapHardLimit=0x10000000", dockerfile);
        Assert.Contains("DOTNET_TieredPGO=0", dockerfile);
        Assert.Contains("fonts-dejavu-core", dockerfile);

        var wwwrootHtmls = Directory.GetFiles(Path.Combine(root, "wwwroot"), "*.html", SearchOption.AllDirectories);
        Assert.Single(wwwrootHtmls);
        Assert.EndsWith("index.html", wwwrootHtmls[0], StringComparison.OrdinalIgnoreCase);

        var cshtmlFiles = Directory.GetFiles(root, "*.cshtml", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToArray();
        Assert.True(cshtmlFiles.Length == 0, "Expected zero .cshtml files outside build outputs.");
    }
}
