using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed record EmailSendRequest(
    string ToEmail,
    string? ToName,
    string Subject,
    string HtmlContent,
    string? TextContent = null);

public sealed record EmailDeliveryResult(
    bool Success,
    string Provider,
    string? MessageId,
    int StatusCode,
    string Message,
    bool ConfigRequired = false);

public sealed record EmailConfigStatusDto(
    bool Configured,
    string Provider,
    string Source,
    string? SenderEmail,
    string? SenderName,
    string? ReplyToEmail,
    bool HasApiKey,
    string? MaskedApiKey,
    bool SmtpFallbackConfigured,
    string? SmtpHost,
    int? SmtpPort,
    string Note,
    string[] RequiredEnvVars);

public sealed class SaveEmailConfigInput
{
    public string? Provider { get; set; } = "BREVO";
    public string? ApiKey { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderName { get; set; }
    public string? ReplyToEmail { get; set; }
    public string? SmtpHost { get; set; }
    public int? SmtpPort { get; set; }
    public string? SmtpUser { get; set; }
    public string? SmtpPass { get; set; }
}

public interface IBrevoEmailService
{
    Task<EmailConfigStatusDto> GetConfigStatusAsync(CancellationToken ct = default);
    Task<EmailConfigStatusDto> SaveConfigAsync(SaveEmailConfigInput input, string actor, CancellationToken ct = default);
    Task<EmailDeliveryResult> SendEmailAsync(EmailSendRequest req, CancellationToken ct = default);
    Task<EmailDeliveryResult> SendContractSigningInviteAsync(Contract contract, ContractParty party, string publicBaseUrl, string? customNote = null, CancellationToken ct = default);
}

/// <summary>
/// Dịch vụ gửi Email thực qua Brevo REST API v3 (POST https://api.brevo.com/v3/smtp/email trên cổng HTTPS 443,
/// vượt qua hạn chế chặn cổng SMTP 25/465/587 của Render Free).
/// Tự động nạp cấu hình từ DB (EmailGatewayConfigs) hoặc biến môi trường (BREVO_API_KEY / SMTP_PASS dạng xkeysib-, BREVO_SENDER_EMAIL, BREVO_SENDER_NAME).
/// </summary>
public sealed class BrevoEmailService(
    AppDbContext db,
    IHttpClientFactory httpClientFactory,
    ILogger<BrevoEmailService> logger) : IBrevoEmailService
{
    public const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";

    private sealed record ResolvedEmailConfig(
        string? BrevoApiKey,
        string? SenderEmail,
        string SenderName,
        string? ReplyToEmail,
        string? SmtpHost,
        int SmtpPort,
        string? SmtpUser,
        string? SmtpPass,
        string Source);

    public async Task<EmailConfigStatusDto> GetConfigStatusAsync(CancellationToken ct = default)
    {
        var cfg = await ResolveConfigAsync(ct);
        var edgeRelayUrl = Environment.GetEnvironmentVariable("EDGE_EMAIL_RELAY_URL")?.Trim();
        var hasBrevo = !string.IsNullOrWhiteSpace(cfg.BrevoApiKey) && !string.IsNullOrWhiteSpace(cfg.SenderEmail);
        var hasEdgeRelay = !string.IsNullOrWhiteSpace(edgeRelayUrl);
        var hasSmtp = !string.IsNullOrWhiteSpace(cfg.SmtpHost) && !string.IsNullOrWhiteSpace(cfg.SenderEmail);
        var provider = hasBrevo ? "BREVO_API_V3" : (hasEdgeRelay ? "CLOUDFLARE_EDGE_BREVO" : (hasSmtp ? "SMTP_FALLBACK" : "UNCONFIGURED"));
        var note = hasBrevo
            ? $"Sẵn sàng gửi email thực qua Brevo REST API v3 (HTTPS 443) bằng tài khoản {cfg.SenderEmail}."
            : hasEdgeRelay
                ? "Sẵn sàng gửi email thực qua Cloudflare Edge Relay -> Brevo REST API v3 (HTTPS 443)."
                : hasSmtp
                    ? $"Đang dùng SMTP fallback ({cfg.SmtpHost}:{cfg.SmtpPort}). Lưu ý: Render Free chặn cổng SMTP 25/465/587, khuyến nghị cấu hình BREVO_API_KEY để gửi qua HTTPS 443."
                    : "Chưa cấu hình Brevo API Key hoặc Email người gửi. Hãy thiết lập biến môi trường BREVO_API_KEY & BREVO_SENDER_EMAIL trên Render hoặc lưu trực tiếp trong form bên dưới.";

        return new EmailConfigStatusDto(
            Configured: hasBrevo || hasEdgeRelay || hasSmtp,
            Provider: provider,
            Source: hasEdgeRelay && !hasBrevo ? "cloudflare-edge" : cfg.Source,
            SenderEmail: cfg.SenderEmail,
            SenderName: cfg.SenderName,
            ReplyToEmail: cfg.ReplyToEmail,
            HasApiKey: !string.IsNullOrWhiteSpace(cfg.BrevoApiKey),
            MaskedApiKey: MaskSecret(cfg.BrevoApiKey),
            SmtpFallbackConfigured: hasSmtp,
            SmtpHost: cfg.SmtpHost,
            SmtpPort: string.IsNullOrWhiteSpace(cfg.SmtpHost) ? null : cfg.SmtpPort,
            Note: note,
            RequiredEnvVars: ["BREVO_API_KEY", "BREVO_SENDER_EMAIL", "BREVO_SENDER_NAME"]);
    }

    public async Task<EmailConfigStatusDto> SaveConfigAsync(SaveEmailConfigInput input, string actor, CancellationToken ct = default)
    {
        var existing = await db.EmailGatewayConfigs.OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (existing == null)
        {
            existing = new EmailGatewayConfig();
            db.EmailGatewayConfigs.Add(existing);
        }

        existing.Provider = string.IsNullOrWhiteSpace(input.Provider) ? "BREVO" : input.Provider.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.ApiKey))
            existing.ApiKey = input.ApiKey.Trim();
        if (input.SenderEmail != null)
            existing.SenderEmail = string.IsNullOrWhiteSpace(input.SenderEmail) ? null : input.SenderEmail.Trim();
        if (input.SenderName != null)
            existing.SenderName = string.IsNullOrWhiteSpace(input.SenderName) ? null : input.SenderName.Trim();
        if (input.ReplyToEmail != null)
            existing.ReplyToEmail = string.IsNullOrWhiteSpace(input.ReplyToEmail) ? null : input.ReplyToEmail.Trim();
        if (input.SmtpHost != null)
            existing.SmtpHost = string.IsNullOrWhiteSpace(input.SmtpHost) ? null : input.SmtpHost.Trim();
        if (input.SmtpPort.HasValue && input.SmtpPort.Value > 0)
            existing.SmtpPort = input.SmtpPort.Value;
        if (input.SmtpUser != null)
            existing.SmtpUser = string.IsNullOrWhiteSpace(input.SmtpUser) ? null : input.SmtpUser.Trim();
        if (!string.IsNullOrWhiteSpace(input.SmtpPass))
            existing.SmtpPass = input.SmtpPass.Trim();

        existing.UpdatedBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return await GetConfigStatusAsync(ct);
    }

    public async Task<EmailDeliveryResult> SendEmailAsync(EmailSendRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.ToEmail) || !req.ToEmail.Contains('@'))
        {
            return new EmailDeliveryResult(
                Success: false,
                Provider: "VALIDATION",
                MessageId: null,
                StatusCode: 400,
                Message: $"Địa chỉ email người nhận '{req.ToEmail}' không hợp lệ.");
        }

        var cfg = await ResolveConfigAsync(ct);

        // Ưu tiên 1: Brevo REST API v3 qua HTTPS 443 (không bị chặn cổng SMTP)
        if (!string.IsNullOrWhiteSpace(cfg.BrevoApiKey))
        {
            if (string.IsNullOrWhiteSpace(cfg.SenderEmail) || !cfg.SenderEmail.Contains('@'))
            {
                return new EmailDeliveryResult(
                    Success: false,
                    Provider: "UNCONFIGURED",
                    MessageId: null,
                    StatusCode: 400,
                    Message: "Đã tìm thấy Brevo API Key nhưng thiếu Email người gửi (BREVO_SENDER_EMAIL). Vui lòng cấu hình email sender đã xác thực trên Brevo.",
                    ConfigRequired: true);
            }

            return await SendViaBrevoApiAsync(cfg, req, ct);
        }

        // Ưu tiên 1.5: Cloudflare Edge Email Relay (HTTPS 443 -> Brevo REST API v3 tập trung)
        var edgeRelayUrl = Environment.GetEnvironmentVariable("EDGE_EMAIL_RELAY_URL")?.Trim();
        if (!string.IsNullOrWhiteSpace(edgeRelayUrl))
        {
            return await SendViaCloudflareEdgeAsync(edgeRelayUrl, cfg, req, ct);
        }

        // Ưu tiên 2: SMTP fallback chỉ khi SMTP_HOST được cấu hình tường minh và không có Brevo API key
        if (!string.IsNullOrWhiteSpace(cfg.SmtpHost))
        {
            if (string.IsNullOrWhiteSpace(cfg.SenderEmail) || !cfg.SenderEmail.Contains('@'))
            {
                return new EmailDeliveryResult(
                    Success: false,
                    Provider: "UNCONFIGURED",
                    MessageId: null,
                    StatusCode: 400,
                    Message: "Thiếu địa chỉ email người gửi (BREVO_SENDER_EMAIL hoặc SMTP_FROM) cho cấu hình SMTP.",
                    ConfigRequired: true);
            }
            return await SendViaSmtpFallbackAsync(cfg, req, ct);
        }

        // Không cấu hình -> trả về thông báo trung thực, rõ biến môi trường cần thiết, tuyệt đối không báo thành công giả
        return new EmailDeliveryResult(
            Success: false,
            Provider: "UNCONFIGURED",
            MessageId: null,
            StatusCode: 412,
            Message: "Chưa cấu hình Brevo Email! Render Free chặn cổng SMTP (25/465/587), vui lòng thiết lập biến môi trường BREVO_API_KEY (xkeysib-...) và BREVO_SENDER_EMAIL (hoặc nhập trong mục Cấu hình Brevo Email) để gửi qua Brevo REST API v3 (HTTPS 443).",
            ConfigRequired: true);
    }

    private async Task<EmailDeliveryResult> SendViaCloudflareEdgeAsync(
        string relayUrl,
        ResolvedEmailConfig cfg,
        EmailSendRequest req,
        CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("BrevoEmail");
            client.Timeout = TimeSpan.FromSeconds(20);
            using var msg = new HttpRequestMessage(HttpMethod.Post, relayUrl);
            msg.Headers.Add("X-VinaCore-App", "MiniContract");
            var relayToken = Environment.GetEnvironmentVariable("EDGE_EMAIL_RELAY_TOKEN")?.Trim();
            if (!string.IsNullOrWhiteSpace(relayToken))
                msg.Headers.Add("X-VinaCore-Email-Token", relayToken);

            var payload = new
            {
                fromEmail = string.IsNullOrWhiteSpace(cfg.SenderEmail) ? null : cfg.SenderEmail,
                fromName = string.IsNullOrWhiteSpace(cfg.SenderName) ? "VinaCore MiniContract" : cfg.SenderName,
                to = new[] { new { email = req.ToEmail.Trim(), name = string.IsNullOrWhiteSpace(req.ToName) ? req.ToEmail.Trim() : req.ToName.Trim() } },
                subject = req.Subject.Trim(),
                htmlContent = req.HtmlContent,
                textContent = req.TextContent
            };
            msg.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var resp = await client.SendAsync(msg, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            string? messageId = null;
            string? errMsg = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("messageId", out var mid) && mid.ValueKind == JsonValueKind.String)
                    messageId = mid.GetString();
                if (doc.RootElement.TryGetProperty("message", out var em) && em.ValueKind == JsonValueKind.String)
                    errMsg = em.GetString();
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Không phân tích được phản hồi JSON từ Cloudflare Edge Email Relay (HTTP {StatusCode})", (int)resp.StatusCode);
            }

            if (resp.IsSuccessStatusCode)
            {
                return new EmailDeliveryResult(
                    Success: true,
                    Provider: "CLOUDFLARE_EDGE_BREVO",
                    MessageId: messageId,
                    StatusCode: (int)resp.StatusCode,
                    Message: $"Đã gửi email thành công qua Cloudflare Edge -> Brevo v3 tới {req.ToEmail.Trim()}.");
            }
            return new EmailDeliveryResult(
                Success: false,
                Provider: "CLOUDFLARE_EDGE_BREVO",
                MessageId: null,
                StatusCode: (int)resp.StatusCode,
                Message: $"Cloudflare Edge Email HTTP {(int)resp.StatusCode}: {errMsg ?? (body.Length > 200 ? body[..200] : body)}");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Lỗi gửi email qua Cloudflare Edge Relay tới {Email}", req.ToEmail);
            return new EmailDeliveryResult(
                Success: false,
                Provider: "CLOUDFLARE_EDGE_BREVO",
                MessageId: null,
                StatusCode: 502,
                Message: $"Lỗi kết nối Cloudflare Edge Email: {ex.Message}");
        }
    }

    public async Task<EmailDeliveryResult> SendContractSigningInviteAsync(
        Contract contract,
        ContractParty party,
        string publicBaseUrl,
        string? customNote = null,
        CancellationToken ct = default)
    {
        var toEmail = !string.IsNullOrWhiteSpace(party.Email) ? party.Email.Trim() : (party.UserEmail ?? "").Trim();
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return new EmailDeliveryResult(
                Success: false,
                Provider: "VALIDATION",
                MessageId: null,
                StatusCode: 400,
                Message: $"Bên ký '{party.Name}' chưa có địa chỉ Email nhận thông báo.");
        }

        var cleanBase = string.IsNullOrWhiteSpace(publicBaseUrl) ? "" : publicBaseUrl.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(party.UserToken))
        {
            return new EmailDeliveryResult(
                Success: false,
                Provider: "VALIDATION",
                MessageId: null,
                StatusCode: 400,
                Message: $"Bên ký '{party.Name}' chưa có mã ký. Hãy gửi ký hợp đồng trước rồi gửi email.");
        }
        var token = party.UserToken;
        var signLink = string.IsNullOrWhiteSpace(cleanBase)
            ? $"/ESign/CustomerSign?token={Uri.EscapeDataString(token)}"
            : $"{cleanBase}/ESign/CustomerSign?token={Uri.EscapeDataString(token)}";

        var contractNo = contract.DisplayNo;
        var valueText = $"{contract.Value:N0} {contract.CurrencyCode}";
        var recipientName = string.IsNullOrWhiteSpace(party.RepresentName) ? party.Name : party.RepresentName!;
        var noteHtml = string.IsNullOrWhiteSpace(customNote)
            ? ""
            : $"<p style=\"margin:12px 0;padding:10px 12px;background:#fefce8;border-left:3px solid #eab308;color:#713f12;\"><b>Ghi chú từ đơn vị gửi:</b> {WebUtility.HtmlEncode(customNote.Trim())}</p>";
        var accessKeyHtml = string.IsNullOrWhiteSpace(party.AccessKey)
            ? ""
            : $"<tr><td style=\"padding:6px 10px;color:#475569;\">Mã truy cập (AccessKey):</td><td style=\"padding:6px 10px;font-weight:700;font-family:monospace;\">{WebUtility.HtmlEncode(party.AccessKey)}</td></tr>";

        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:640px;margin:0 auto;border:1px solid #cbd5e1;border-radius:10px;overflow:hidden;color:#0f172a;">
              <div style="background:#0f766e;color:#ffffff;padding:18px 24px;">
                <div style="font-size:12px;letter-spacing:0.08em;text-transform:uppercase;opacity:0.9;">VINACORE MINICONTRACT · HỢP ĐỒNG ĐIỆN TỬ</div>
                <h2 style="margin:6px 0 0;font-size:19px;">Mời xem và ký kết Hợp đồng điện tử</h2>
              </div>
              <div style="padding:22px 24px;line-height:1.6;">
                <p style="margin-top:0;">Kính gửi <b>{WebUtility.HtmlEncode(recipientName)}</b> ({WebUtility.HtmlEncode(party.CustomerName ?? party.Name)}),</p>
                <p>Quý đối tác nhận được lời mời xem xét và thực hiện <b>ký điện tử / ký số</b> đối với hợp đồng sau trên hệ thống <b>MiniContract</b>:</p>
                <table style="width:100%;border-collapse:collapse;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;margin:14px 0;">
                  <tr><td style="padding:7px 10px;color:#475569;width:36%;">Số hợp đồng:</td><td style="padding:7px 10px;font-weight:700;">{WebUtility.HtmlEncode(contractNo)} ({WebUtility.HtmlEncode(contract.Code)})</td></tr>
                  <tr><td style="padding:7px 10px;color:#475569;">Tên hợp đồng:</td><td style="padding:7px 10px;font-weight:700;">{WebUtility.HtmlEncode(contract.Title)}</td></tr>
                  <tr><td style="padding:7px 10px;color:#475569;">Giá trị hợp đồng:</td><td style="padding:7px 10px;font-weight:700;color:#0f766e;">{WebUtility.HtmlEncode(valueText)}</td></tr>
                  <tr><td style="padding:7px 10px;color:#475569;">Mã phiên ký (Token):</td><td style="padding:7px 10px;font-family:monospace;">{WebUtility.HtmlEncode(token)}</td></tr>
                  {accessKeyHtml}
                </table>
                {noteHtml}
                <div style="text-align:center;margin:22px 0;">
                  <a href="{WebUtility.HtmlEncode(signLink)}" style="display:inline-block;background:#059669;color:#ffffff;text-decoration:none;font-weight:700;padding:12px 26px;border-radius:8px;font-size:15px;">
                    Mở Hợp đồng &amp; Ký điện tử ngay
                  </a>
                </div>
                <p style="font-size:12.5px;color:#475569;">Hoặc sao chép liên kết sau vào trình duyệt:<br/><span style="font-family:monospace;word-break:break-all;">{WebUtility.HtmlEncode(signLink)}</span></p>
                <hr style="border:0;border-top:1px solid #e2e8f0;margin:18px 0;" />
                <p style="font-size:12px;color:#64748b;margin-bottom:0;">
                  Hợp đồng điện tử có giá trị pháp lý theo Luật Giao dịch điện tử số 20/2023/QH15 và được bảo vệ dữ liệu theo Nghị định 13/2023/NĐ-CP.
                </p>
              </div>
            </div>
            """;

        var text = $"Kính gửi {recipientName},\n" +
                   $"Quý đối tác được mời ký Hợp đồng điện tử {contractNo} — {contract.Title} (Giá trị: {valueText}).\n" +
                   $"Liên kết ký điện tử: {signLink}\n" +
                   $"Mã phiên ký: {token}";

        return await SendEmailAsync(new EmailSendRequest(
            ToEmail: toEmail,
            ToName: recipientName,
            Subject: $"[MiniContract] Mời ký Hợp đồng điện tử {contractNo} — {contract.Title}",
            HtmlContent: html,
            TextContent: text), ct);
    }

    private async Task<EmailDeliveryResult> SendViaBrevoApiAsync(ResolvedEmailConfig cfg, EmailSendRequest req, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("brevo-api");
            client.Timeout = TimeSpan.FromSeconds(15);

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
            httpReq.Headers.TryAddWithoutValidation("api-key", cfg.BrevoApiKey);
            httpReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var payload = new Dictionary<string, object?>
            {
                ["sender"] = new { name = cfg.SenderName, email = cfg.SenderEmail },
                ["to"] = new[] { new { email = req.ToEmail.Trim(), name = string.IsNullOrWhiteSpace(req.ToName) ? req.ToEmail.Trim() : req.ToName.Trim() } },
                ["subject"] = req.Subject,
                ["htmlContent"] = req.HtmlContent,
                ["textContent"] = string.IsNullOrWhiteSpace(req.TextContent) ? StripHtml(req.HtmlContent) : req.TextContent
            };
            if (!string.IsNullOrWhiteSpace(cfg.ReplyToEmail) && cfg.ReplyToEmail.Contains('@'))
            {
                payload["replyTo"] = new { email = cfg.ReplyToEmail.Trim(), name = cfg.SenderName };
            }

            httpReq.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var res = await client.SendAsync(httpReq, ct);
            var body = await res.Content.ReadAsStringAsync(ct);

            if (res.IsSuccessStatusCode)
            {
                string? messageId = null;
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("messageId", out var mid))
                        messageId = mid.GetString();
                }
                catch (JsonException ex)
                {
                    logger.LogWarning(ex, "Không phân tích được phản hồi JSON từ Brevo API v3 (HTTP {StatusCode})", (int)res.StatusCode);
                }

                logger.LogInformation("Brevo API v3 gửi email thành công tới {ToEmail}, HTTP {StatusCode}, MessageId={MessageId}",
                    req.ToEmail, (int)res.StatusCode, messageId);

                return new EmailDeliveryResult(
                    Success: true,
                    Provider: "BREVO_API_V3",
                    MessageId: messageId ?? $"brevo-{(int)res.StatusCode}",
                    StatusCode: (int)res.StatusCode,
                    Message: $"Đã gửi email thành công tới {req.ToEmail} qua Brevo API v3 (HTTP {(int)res.StatusCode}, MessageId: {messageId ?? "OK"}).");
            }

            var errDetail = ParseBrevoError(body);
            var hint = (int)res.StatusCode == 401
                ? " Kiểm tra lại BREVO_API_KEY (phải là API v3 key bắt đầu bằng xkeysib-, không phải SMTP key cũ)."
                : errDetail.Contains("sender", StringComparison.OrdinalIgnoreCase)
                    ? $" Hãy xác thực email người gửi '{cfg.SenderEmail}' trong mục Senders & IP trên Brevo."
                    : "";

            logger.LogWarning("Brevo API v3 từ chối gửi email tới {ToEmail}: HTTP {StatusCode} — {Detail}",
                req.ToEmail, (int)res.StatusCode, errDetail);

            return new EmailDeliveryResult(
                Success: false,
                Provider: "BREVO_API_V3",
                MessageId: null,
                StatusCode: (int)res.StatusCode,
                Message: $"Brevo API v3 từ chối gửi email (HTTP {(int)res.StatusCode}): {errDetail}.{hint}");
        }
        catch (TaskCanceledException)
        {
            return new EmailDeliveryResult(
                Success: false,
                Provider: "BREVO_API_V3",
                MessageId: null,
                StatusCode: 504,
                Message: "Kết nối tới Brevo API v3 (https://api.brevo.com/v3/smtp/email) bị hết thời gian chờ (timeout 15s).");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi ngoại lệ khi gọi Brevo API v3 gửi email tới {ToEmail}", req.ToEmail);
            return new EmailDeliveryResult(
                Success: false,
                Provider: "BREVO_API_V3",
                MessageId: null,
                StatusCode: 502,
                Message: $"Không thể kết nối Brevo API v3: {ex.Message}");
        }
    }

    private async Task<EmailDeliveryResult> SendViaSmtpFallbackAsync(ResolvedEmailConfig cfg, EmailSendRequest req, CancellationToken ct)
    {
        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(cfg.SenderEmail!, cfg.SenderName),
                Subject = req.Subject,
                Body = req.HtmlContent,
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            mail.To.Add(new MailAddress(req.ToEmail.Trim(), req.ToName ?? req.ToEmail.Trim()));

            using var smtp = new SmtpClient(cfg.SmtpHost!, cfg.SmtpPort)
            {
                EnableSsl = cfg.SmtpPort is 465 or 587 or 2587,
                Timeout = 10_000
            };
            if (!string.IsNullOrWhiteSpace(cfg.SmtpUser))
                smtp.Credentials = new NetworkCredential(cfg.SmtpUser, cfg.SmtpPass ?? "");

            await smtp.SendMailAsync(mail, ct);
            return new EmailDeliveryResult(
                Success: true,
                Provider: "SMTP_FALLBACK",
                MessageId: $"smtp-{DateTime.UtcNow:yyyyMMddHHmmss}",
                StatusCode: 250,
                Message: $"Đã gửi email thành công tới {req.ToEmail} qua máy chủ SMTP {cfg.SmtpHost}:{cfg.SmtpPort}.");
        }
        catch (Exception ex)
        {
            return new EmailDeliveryResult(
                Success: false,
                Provider: "SMTP_FALLBACK",
                MessageId: null,
                StatusCode: 502,
                Message: $"Gửi qua SMTP ({cfg.SmtpHost}:{cfg.SmtpPort}) thất bại: {ex.Message}. Lưu ý: Render Free chặn cổng SMTP 25/465/587 — hãy cấu hình BREVO_API_KEY để gửi qua Brevo REST API v3 (HTTPS 443).");
        }
    }

    private async Task<ResolvedEmailConfig> ResolveConfigAsync(CancellationToken ct)
    {
        EmailGatewayConfig? dbCfg = null;
        try
        {
            dbCfg = await db.EmailGatewayConfigs.AsNoTracking()
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync(ct);
        }
        catch (Exception ex)
        {
            // Bảng chưa tồn tại ở một số test tối giản -> rơi về env vars
            logger.LogWarning(ex, "Không đọc được EmailGatewayConfigs từ DB; sử dụng cấu hình môi trường dự phòng.");
        }

        var envBrevoKey = Environment.GetEnvironmentVariable("BREVO_API_KEY")
            ?? Environment.GetEnvironmentVariable("SENDINBLUE_API_KEY");
        var envSmtpPass = Environment.GetEnvironmentVariable("SMTP_PASS");
        if (string.IsNullOrWhiteSpace(envBrevoKey) && !string.IsNullOrWhiteSpace(envSmtpPass) &&
            envSmtpPass.Trim().StartsWith("xkeysib-", StringComparison.OrdinalIgnoreCase))
        {
            envBrevoKey = envSmtpPass.Trim();
        }

        var envSenderEmail = FirstEmail(
            Environment.GetEnvironmentVariable("BREVO_SENDER_EMAIL"),
            Environment.GetEnvironmentVariable("SMTP_FROM"),
            Environment.GetEnvironmentVariable("SMTP_USER"));
        var envSenderName = Environment.GetEnvironmentVariable("BREVO_SENDER_NAME")
            ?? Environment.GetEnvironmentVariable("SMTP_FROM_NAME");
        var envSmtpHost = Environment.GetEnvironmentVariable("SMTP_HOST");
        var envSmtpPort = int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out var p) && p > 0 ? p : 587;
        var envSmtpUser = Environment.GetEnvironmentVariable("SMTP_USER");

        var dbKey = dbCfg?.ApiKey?.Trim();
        var resolvedKey = !string.IsNullOrWhiteSpace(dbKey) ? dbKey : envBrevoKey?.Trim();
        var resolvedSender = FirstEmail(dbCfg?.SenderEmail, envSenderEmail);
        var resolvedName = !string.IsNullOrWhiteSpace(dbCfg?.SenderName)
            ? dbCfg.SenderName.Trim()
            : (!string.IsNullOrWhiteSpace(envSenderName) ? envSenderName.Trim() : "MiniContract — Hợp đồng Điện tử");
        var resolvedReplyTo = FirstEmail(dbCfg?.ReplyToEmail, resolvedSender);
        var resolvedSmtpHost = !string.IsNullOrWhiteSpace(dbCfg?.SmtpHost) ? dbCfg.SmtpHost.Trim() : envSmtpHost?.Trim();
        var resolvedSmtpPort = dbCfg?.SmtpPort is > 0 ? dbCfg.SmtpPort.Value : envSmtpPort;
        var resolvedSmtpUser = !string.IsNullOrWhiteSpace(dbCfg?.SmtpUser) ? dbCfg.SmtpUser.Trim() : envSmtpUser?.Trim();
        var resolvedSmtpPass = !string.IsNullOrWhiteSpace(dbCfg?.SmtpPass) ? dbCfg.SmtpPass.Trim() : envSmtpPass?.Trim();

        var source = !string.IsNullOrWhiteSpace(dbKey) || !string.IsNullOrWhiteSpace(dbCfg?.SenderEmail)
            ? "DB"
            : (!string.IsNullOrWhiteSpace(envBrevoKey) || !string.IsNullOrWhiteSpace(envSmtpHost) ? "ENV" : "NONE");

        return new ResolvedEmailConfig(
            BrevoApiKey: resolvedKey,
            SenderEmail: resolvedSender,
            SenderName: resolvedName,
            ReplyToEmail: resolvedReplyTo,
            SmtpHost: resolvedSmtpHost,
            SmtpPort: resolvedSmtpPort,
            SmtpUser: resolvedSmtpUser,
            SmtpPass: resolvedSmtpPass,
            Source: source);
    }

    private static string? FirstEmail(params string?[] candidates)
    {
        foreach (var c in candidates)
        {
            if (!string.IsNullOrWhiteSpace(c) && c.Contains('@')) return c.Trim();
        }
        return null;
    }

    private static string? MaskSecret(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) return null;
        var s = secret.Trim();
        if (s.Length <= 10) return new string('*', s.Length);
        return $"{s[..8]}••••••{s[^4..]}";
    }

    private static string ParseBrevoError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "Không có nội dung lỗi từ Brevo";
        try
        {
            using var doc = JsonDocument.Parse(body);
            var code = doc.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            var msg = doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : null;
            if (!string.IsNullOrWhiteSpace(msg))
                return string.IsNullOrWhiteSpace(code) ? msg : $"[{code}] {msg}";
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"[BrevoEmailService] ParseBrevoError JSON parse fallback: {ex.Message}");
        }
        return body.Length > 220 ? body[..220] + "…" : body;
    }

    private static string StripHtml(string html)
        => System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]+>", " ").Trim();
}
