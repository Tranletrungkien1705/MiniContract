using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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
/// E2E Domain Workflow &amp; Security tests cho MiniContract:
/// Draft Contract -> Send / OTP &amp; Signing Flow -> Verify Audit / Cert Metadata -> Amend &amp; Terminate + PDF (%PDF-) / Excel (PK) + Guest 401.
/// </summary>
public class DomainWorkflowE2ETests
{
    private static async Task<(WebApplication app, HttpClient guestClient, HttpClient authClient, AppDbContext db, IContractService svc, IContractEnterpriseService entSvc, OtpService otp, SignatureService sig, SqliteConnection conn, string otpPath)> StartTestServerAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);

        var otpPath = Path.Combine(Path.GetTempPath(), $"mc_e2e_otp_{Guid.NewGuid():N}.json");
        var otp = new OtpService(otpPath);
        var sig = new SignatureService();
        var svc = new ContractService(db, sig, otp);
        var entSvc = new ContractEnterpriseService(db, svc);
        var exportSvc = new ContractExportService(db, svc);
        var w3 = new TurboBWave3Service(db, sig);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<ITenantContext>(tenant);
        builder.Services.AddSingleton(db);
        builder.Services.AddSingleton<ISignatureService>(sig);
        builder.Services.AddSingleton(otp);
        builder.Services.AddScoped<IContractService>(_ => svc);
        builder.Services.AddScoped<IContractEnterpriseService>(_ => entSvc);
        builder.Services.AddScoped<IContractExportService>(_ => exportSvc);
        builder.Services.AddScoped<ITurboBWave3Service>(_ => w3);
        builder.Services.AddScoped<IContractTypeService, ContractTypeService>();
        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
        builder.Services.AddScoped<ICustomerService, CustomerService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ITempContractService, TempContractService>();
        builder.Services.AddFleetObs();
        builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();

        var baseUri = new Uri(app.Urls.First());
        var guestClient = new HttpClient { BaseAddress = baseUri };
        var authHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        var authClient = new HttpClient(authHandler) { BaseAddress = baseUri };

        var loginResp = await authClient.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
        loginResp.EnsureSuccessStatusCode();

        return (app, guestClient, authClient, db, svc, entSvc, otp, sig, conn, otpPath);
    }

    [Fact]
    public async Task EndToEnd_Draft_SendOtp_SignFlow_AuditCertMetadata_Amend_Terminate_Export_And_Guest401()
    {
        var (app, guest, auth, db, svc, _, otp, sig, conn, otpPath) = await StartTestServerAsync();
        using (conn)
        {
            try
            {
                // 1. Guest 401 checks across contracts, workflows, and exports
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/contracts")).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/export/contracts.pdf")).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/export/contracts.xlsx")).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/v1/contract-pro/workflows/1/transition", new { targetStage = "LegalReview" })).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/v1/contract-pro/workflows/1/amend", new { reason = "Test" })).StatusCode);

                // 2. Create Draft Contract with Party A & Party B
                var contractId = await svc.CreateAsync(
                    new Contract
                    {
                        Title = "HĐ Cung cấp Giải pháp Chuyển đổi số E2E",
                        Body = "Điều 1: Phạm vi dịch vụ. Điều 2: Thanh toán và bảo mật.",
                        Value = 420_000_000m,
                        CurrencyCode = "VND",
                        EffDateStart = DateTime.Today,
                        EffDateEnd = DateTime.Today.AddDays(365),
                        SigningMode = "SEQUENTIAL"
                    },
                    [
                        new ContractParty { Name = "Công ty CP Công nghệ VinaCore", Email = "legal@vinacore.vn", TaxCode = "0101234567", Role = PartyRole.PartyA, SignOrder = 1, AccessKey = "AK_PARTYA_123" },
                        new ContractParty { Name = "Đối tác Phương Nam", Email = "sign@phuongnam.vn", TaxCode = "0309876543", Role = PartyRole.PartyB, SignOrder = 2, AccessKey = "AK_PARTYB_456" }
                    ]);

                var created = await svc.GetAsync(contractId);
                Assert.NotNull(created);
                Assert.Equal(ContractStatus.Draft, created!.Status);
                var partyA = created.Parties.First(p => p.Role == PartyRole.PartyA);
                var partyB = created.Parties.First(p => p.Role == PartyRole.PartyB);

                // 3. Transition Draft -> LegalReview -> WaitingPartyA
                var revResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/transition", new
                {
                    targetStage = "LegalReview",
                    signingMode = "SEQUENTIAL",
                    note = "Trình pháp chế kiểm tra điều khoản"
                });
                revResp.EnsureSuccessStatusCode();

                var waitAResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/transition", new
                {
                    targetStage = "WaitingPartyA",
                    signingMode = "SEQUENTIAL",
                    note = "Phát hành ký số tuần tự"
                });
                waitAResp.EnsureSuccessStatusCode();

                // 4. Send OTP via HTTP (must succeed without leaking OTP code in response)
                var sendOtpResp = await auth.PostAsync($"/api/v1/contracts/{contractId}/parties/{partyB.Id}/otp", null);
                sendOtpResp.EnsureSuccessStatusCode();
                var sendOtpJson = await sendOtpResp.Content.ReadAsStringAsync();
                Assert.DoesNotContain("\"code\"", sendOtpJson, StringComparison.OrdinalIgnoreCase);

                // 5. Signing Flow: Party A signs with DigitalCertificate, then Party B signs with OTP
                var signAResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/sign-party", new
                {
                    partyId = partyA.Id,
                    method = SignMethod.DigitalCertificate,
                    signingMode = "SEQUENTIAL"
                });
                signAResp.EnsureSuccessStatusCode();
                using var signADoc = JsonDocument.Parse(await signAResp.Content.ReadAsStringAsync());
                Assert.Equal("WaitingPartyB", signADoc.RootElement.GetProperty("workflowStage").GetString());

                var otpCode = otp.Generate(partyB.Id);
                var signBResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/sign-party", new
                {
                    partyId = partyB.Id,
                    method = SignMethod.Otp,
                    otpCode,
                    signingMode = "SEQUENTIAL"
                });
                signBResp.EnsureSuccessStatusCode();
                using var signBDoc = JsonDocument.Parse(await signBResp.Content.ReadAsStringAsync());
                Assert.Equal("FullyExecuted", signBDoc.RootElement.GetProperty("workflowStage").GetString());

                // 6. Verify Audit Trail & Certificate / Signature Metadata
                var auditsResp = await auth.GetAsync($"/api/v1/contract-pro/workflows/{contractId}/audits");
                auditsResp.EnsureSuccessStatusCode();
                using var auditsDoc = JsonDocument.Parse(await auditsResp.Content.ReadAsStringAsync());
                var auditItems = auditsDoc.RootElement.GetProperty("items");
                Assert.True(auditItems.GetArrayLength() >= 4);

                var executed = await db.Contracts
                    .AsNoTracking()
                    .Include(c => c.Parties)
                    .Include(c => c.Signatures)
                    .FirstAsync(c => c.Id == contractId);
                Assert.Equal(ContractStatus.Completed, executed.Status);
                Assert.All(executed.Parties, p => Assert.True(p.HasSigned));
                Assert.Equal(2, executed.Signatures.Count);

                var certSig = executed.Signatures.First(s => s.PartyId == partyA.Id);
                Assert.Equal(SignMethod.DigitalCertificate, certSig.Method);
                Assert.False(string.IsNullOrWhiteSpace(certSig.SignatureValue));
                Assert.False(string.IsNullOrWhiteSpace(certSig.CertSubject));
                Assert.True(sig.Verify(contractId, executed.Title, executed.Body, partyA.Name, certSig.SignatureValue));

                var otpSig = executed.Signatures.First(s => s.PartyId == partyB.Id);
                Assert.Equal(SignMethod.Otp, otpSig.Method);
                Assert.Equal("OTP-Gateway", otpSig.CertIssuer);

                // 7. Export PDF (%PDF-) & Excel (PK) before termination
                var listPdfResp = await auth.GetAsync("/api/v1/export/contracts.pdf");
                listPdfResp.EnsureSuccessStatusCode();
                var listPdfBytes = await listPdfResp.Content.ReadAsByteArrayAsync();
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(listPdfBytes, 0, 5));

                var singlePdfResp = await auth.GetAsync($"/api/v1/export/contracts/{contractId}/pdf");
                singlePdfResp.EnsureSuccessStatusCode();
                var singlePdfBytes = await singlePdfResp.Content.ReadAsByteArrayAsync();
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(singlePdfBytes, 0, 5));

                var xlsxResp = await auth.GetAsync("/api/v1/export/contracts.xlsx");
                xlsxResp.EnsureSuccessStatusCode();
                var xlsxBytes = await xlsxResp.Content.ReadAsByteArrayAsync();
                Assert.Equal(new byte[] { (byte)'P', (byte)'K', 0x03, 0x04 }, xlsxBytes[..4]);
                using (var ms = new MemoryStream(xlsxBytes))
                using (var wb = new XLWorkbook(ms))
                {
                    Assert.True(wb.Worksheets.Count >= 1);
                    Assert.True(wb.Worksheet(1).RowsUsed().Count() >= 2);
                }

                // 8. Amend Contract (creates linked Annex) & Terminate original Contract
                var amendResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/amend", new
                {
                    newValue = 485_000_000m,
                    reason = "Phụ lục mở rộng gói bảo trì 12 tháng"
                });
                amendResp.EnsureSuccessStatusCode();
                using var amendDoc = JsonDocument.Parse(await amendResp.Content.ReadAsStringAsync());
                var amendmentId = amendDoc.RootElement.GetProperty("amendmentId").GetInt32();
                var amendment = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == amendmentId);
                Assert.Equal(contractId, amendment.AmendedFromContractId);
                Assert.Equal(485_000_000m, amendment.Value);

                var termResp = await auth.PostAsJsonAsync($"/api/v1/contract-pro/workflows/{contractId}/terminate", new
                {
                    targetStage = "Terminated",
                    reason = "Thanh lý hợp đồng gốc sau khi ký phụ lục thay thế"
                });
                termResp.EnsureSuccessStatusCode();
                var terminated = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
                Assert.Equal("Terminated", terminated.WorkflowStage);
                Assert.Equal(EffStatus.Finished, terminated.EffStatus);
            }
            finally
            {
                guest.Dispose();
                auth.Dispose();
                await app.StopAsync();
                SqliteConnection.ClearAllPools();
                if (File.Exists(otpPath)) File.Delete(otpPath);
            }
        }
    }
}
