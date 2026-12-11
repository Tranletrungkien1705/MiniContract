using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Kiểm thử nâng cấp MiniContract:
/// 1) PDF Hợp đồng thương mại Việt Nam chuẩn pháp lý 10 Điều + Dấu Chữ ký điện tử + Ảnh PNG chữ ký.
/// 2) Ký điện tử tương tác (DRAW / TYPE / CKS) gắn chứng thư X.509 RSA-SHA256.
/// 3) Dịch vụ gửi Email thực qua Brevo REST API v3 (HTTPS 443) + cấu hình DB/Env trung thực.
/// </summary>
public class CommercialPdfESignAndBrevoTests
{
    // Ảnh PNG 1x1 màu xanh hợp lệ dùng để kiểm thử nhúng ảnh chữ ký tay vào PDF
    private const string SampleSignaturePngDataUrl =
        "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private static async Task<(AppDbContext db, ContractService contractSvc, ContractExportService exportSvc, ContractTemplateService tplSvc, SignatureService sigSvc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        var sigSvc = new SignatureService();
        var contractSvc = new ContractService(db, sigSvc, new OtpService());
        var exportSvc = new ContractExportService(db, contractSvc);
        var tplSvc = new ContractTemplateService(db, tenant);
        return (db, contractSvc, exportSvc, tplSvc, sigSvc, conn);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content != null)
                LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return responder(request);
        }
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    [Fact]
    public async Task InteractiveESign_WithDrawnPng_PersistsImageAndRendersCommercialLegalPdfWithStamp()
    {
        var (db, contractSvc, exportSvc, tplSvc, sigSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract
                {
                    Title = "Hợp đồng cung cấp nền tảng quản trị doanh nghiệp 2026",
                    ContractNo = "DV-2026-8899",
                    Value = 125_000_000m,
                    CurrencyCode = "VND",
                    Body = "ĐIỀU KHOẢN BỔ SUNG: Hai bên cam kết nghiệm thu từng giai đoạn trong 15 ngày."
                },
                [
                    new ContractParty
                    {
                        Name = "Công ty Cổ phần Công nghệ VinaCore",
                        CustomerName = "Công ty Cổ phần Công nghệ VinaCore",
                        PartyCode = "PARTY_A",
                        Role = PartyRole.PartyA,
                        TaxCode = "0104614692",
                        Email = "legal@vinacore.vn",
                        RepresentName = "Nguyễn Hoàng Minh",
                        RepresentPosition = "Tổng Giám đốc"
                    },
                    new ContractParty
                    {
                        Name = "Công ty TNHH Thương mại Đông Đô",
                        CustomerName = "Công ty TNHH Thương mại Đông Đô",
                        PartyCode = "PARTY_B1",
                        Role = PartyRole.PartyB,
                        TaxCode = "0107604212",
                        Email = "giamdoc@dongdo.vn",
                        RepresentName = "Đinh Văn Trọng",
                        RepresentPosition = "Giám đốc"
                    }
                ]);

            var before = await contractSvc.GetAsync(id);
            Assert.NotNull(before);
            var partyA = before!.Parties.First(p => p.Role == PartyRole.PartyA);

            var (ok, msg, errCode, updated) = await contractSvc.ApprovedAndSignAsync(id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                PartyId = partyA.Id,
                Method = SignMethod.DigitalCertificate,
                SignType = "ELECTRONIC_DRAW",
                ElementType = "ELECTRONIC",
                SignMode = "DRAW",
                SignerDisplayName = "Nguyễn Hoàng Minh",
                SignatureImageBase64 = SampleSignaturePngDataUrl,
                SigningReason = "Đồng ý ký điện tử toàn bộ 10 điều khoản hợp đồng",
                SignFrom = "WEB_ESIGN_MODAL"
            });

            Assert.True(ok, $"Expected E-Sign success but got: {msg} ({errCode})");
            Assert.NotNull(updated);

            var sig = updated!.Signatures.FirstOrDefault(s => s.PartyId == partyA.Id);
            Assert.NotNull(sig);
            Assert.Equal("DRAW", sig!.SignMode);
            Assert.Equal(SampleSignaturePngDataUrl, sig.SignatureImageBase64);
            Assert.Equal("Nguyễn Hoàng Minh", sig.SignerName);
            Assert.True(sigSvc.Verify(updated.Id, updated.Title, updated.Body, partyA.Name, sig.SignatureValue!));

            // 1. Xuất PDF hợp đồng thương mại đầy đủ (10 điều + dấu chữ ký xanh + ảnh PNG nhúng)
            var pdfBytes = await exportSvc.ExportSingleContractPdfAsync(id);
            Assert.NotNull(pdfBytes);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes!, 0, 5));
            Assert.True(pdfBytes!.Length > 10_000, $"Commercial legal PDF with embedded Unicode font & signature should be substantial, got {pdfBytes.Length} bytes.");

            // 2. Xuất PDF từ thư viện mẫu chuẩn cũng phải nhúng dấu chữ ký hợp lệ không lỗi
            var tplPdf = await tplSvc.RenderServiceContractAsync("hddv-enterprise", id, "pdf");
            Assert.NotNull(tplPdf);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(tplPdf!, 0, 5));
        }
    }

    [Fact]
    public async Task BrevoEmailService_WhenUnconfigured_ReturnsHonestConfigRequiredError()
    {
        var (db, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var prevKey = Environment.GetEnvironmentVariable("BREVO_API_KEY");
            var prevPass = Environment.GetEnvironmentVariable("SMTP_PASS");
            var prevHost = Environment.GetEnvironmentVariable("SMTP_HOST");
            try
            {
                Environment.SetEnvironmentVariable("BREVO_API_KEY", null);
                Environment.SetEnvironmentVariable("SMTP_PASS", null);
                Environment.SetEnvironmentVariable("SMTP_HOST", null);

                var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Created));
                var svc = new BrevoEmailService(db, new StubHttpClientFactory(handler), NullLogger<BrevoEmailService>.Instance);

                var status = await svc.GetConfigStatusAsync();
                Assert.False(status.Configured);
                Assert.Equal("UNCONFIGURED", status.Provider);

                var res = await svc.SendEmailAsync(new EmailSendRequest("test@example.com", "Tester", "Subj", "<p>Hi</p>"));
                Assert.False(res.Success);
                Assert.True(res.ConfigRequired);
                Assert.Contains("BREVO_API_KEY", res.Message);
                Assert.Null(handler.LastRequest);
            }
            finally
            {
                Environment.SetEnvironmentVariable("BREVO_API_KEY", prevKey);
                Environment.SetEnvironmentVariable("SMTP_PASS", prevPass);
                Environment.SetEnvironmentVariable("SMTP_HOST", prevHost);
            }
        }
    }

    [Fact]
    public async Task BrevoEmailService_DbConfig_MasksKey_AndSendsViaBrevoRestApiV3()
    {
        var (db, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var handler = new StubHttpMessageHandler(req =>
            {
                Assert.Equal(HttpMethod.Post, req.Method);
                Assert.Equal(BrevoEmailService.BrevoEndpoint, req.RequestUri?.ToString());
                Assert.True(req.Headers.TryGetValues("api-key", out var vals));
                Assert.Equal("xkeysib-test-fake-unit-key-1234567890", vals.Single());
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent("""{"messageId":"<20261211.brevo.test@smtp-relay.mailin.fr>"}""", Encoding.UTF8, "application/json")
                };
            });

            var svc = new BrevoEmailService(db, new StubHttpClientFactory(handler), NullLogger<BrevoEmailService>.Instance);

            var saved = await svc.SaveConfigAsync(new SaveEmailConfigInput
            {
                Provider = "BREVO",
                ApiKey = "xkeysib-test-fake-unit-key-1234567890",
                SenderEmail = "contracts@vinacore.vn",
                SenderName = "VinaCore MiniContract"
            }, "admin@vinacore.vn");

            Assert.True(saved.Configured);
            Assert.Equal("BREVO_API_V3", saved.Provider);
            Assert.Equal("DB", saved.Source);
            Assert.True(saved.HasApiKey);
            Assert.DoesNotContain("fake-unit-key", saved.MaskedApiKey ?? "");

            var delivery = await svc.SendEmailAsync(new EmailSendRequest(
                ToEmail: "partner@dongdo.vn",
                ToName: "Đinh Văn Trọng",
                Subject: "Mời ký hợp đồng DV-2026-8899",
                HtmlContent: "<p>Mời ký hợp đồng</p>"));

            Assert.True(delivery.Success);
            Assert.Equal("BREVO_API_V3", delivery.Provider);
            Assert.Equal(201, delivery.StatusCode);
            Assert.Equal("<20261211.brevo.test@smtp-relay.mailin.fr>", delivery.MessageId);
            Assert.NotNull(handler.LastRequestBody);
            using var bodyJson = JsonDocument.Parse(handler.LastRequestBody!);
            Assert.Equal("contracts@vinacore.vn", bodyJson.RootElement.GetProperty("sender").GetProperty("email").GetString());
        }
    }
}
