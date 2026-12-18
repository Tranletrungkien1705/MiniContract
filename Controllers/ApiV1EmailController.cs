using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API cấu hình và gửi Email thực qua Brevo REST API v3 (HTTPS 443) cho MiniContract.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/email")]
[Produces("application/json")]
public sealed class ApiV1EmailController(
    IBrevoEmailService emailSvc,
    IContractService contractSvc,
    AppDbContext db) : ControllerBase
{
    [HttpGet("config")]
    public async Task<IActionResult> GetConfig(CancellationToken ct)
        => Ok(await emailSvc.GetConfigStatusAsync(ct));

    [HttpPost("config")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveConfig([FromBody] SaveEmailConfigInput input, CancellationToken ct)
    {
        if (input == null) return BadRequest(new { ok = false, error = "Thiếu dữ liệu cấu hình email." });
        var actor = User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? "admin";
        var status = await emailSvc.SaveConfigAsync(input, actor, ct);
        return Ok(new { ok = true, msg = "Đã lưu cấu hình Brevo Email thành công.", config = status });
    }

    [HttpPost("test")]
    public async Task<IActionResult> SendTestEmail([FromBody] TestEmailReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req?.ToEmail))
            return BadRequest(new { ok = false, error = "Vui lòng nhập địa chỉ email nhận thử nghiệm (toEmail)." });

        var subject = string.IsNullOrWhiteSpace(req.Subject)
            ? "[MiniContract] Kiểm thử kết nối Brevo REST API v3"
            : req.Subject.Trim();
        var bodyMsg = string.IsNullOrWhiteSpace(req.Message)
            ? "Đây là email kiểm thử từ hệ thống Hợp đồng Điện tử VinaCore MiniContract gửi qua Brevo REST API v3 (HTTPS port 443)."
            : req.Message.Trim();

        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #cbd5e1;border-radius:10px;overflow:hidden;">
              <div style="background:#0f766e;color:#fff;padding:16px 20px;">
                <h2 style="margin:0;font-size:17px;">MiniContract — Kiểm thử Brevo Email API v3</h2>
              </div>
              <div style="padding:20px;line-height:1.6;color:#0f172a;">
                <p>{System.Net.WebUtility.HtmlEncode(bodyMsg)}</p>
                <p style="font-size:12.5px;color:#475569;">Thời gian gửi: {DateTime.Now:dd/MM/yyyy HH:mm:ss} (UTC+7)</p>
              </div>
            </div>
            """;

        var result = await emailSvc.SendEmailAsync(new EmailSendRequest(
            ToEmail: req.ToEmail.Trim(),
            ToName: req.ToName,
            Subject: subject,
            HtmlContent: html,
            TextContent: bodyMsg), ct);

        if (!result.Success)
        {
            var code = result.ConfigRequired ? 400 : (result.StatusCode >= 400 && result.StatusCode < 600 ? result.StatusCode : 502);
            return StatusCode(code, new
            {
                ok = false,
                error = result.Message,
                result.Provider,
                result.StatusCode,
                result.ConfigRequired
            });
        }

        return Ok(new
        {
            ok = true,
            msg = result.Message,
            result.Provider,
            result.MessageId,
            result.StatusCode
        });
    }

    [HttpPost("send-contract/{contractId:int}")]
    public async Task<IActionResult> SendContractEmail(int contractId, [FromBody] SendContractEmailReq? req, CancellationToken ct)
    {
        var c = await contractSvc.GetAsync(contractId);
        if (c == null) return NotFound(new { ok = false, error = "Không tìm thấy hợp đồng." });

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var targets = new List<ContractParty>();
        if (req?.PartyId is > 0)
        {
            var found = c.Parties.FirstOrDefault(p => p.Id == req.PartyId.Value);
            if (found == null) return BadRequest(new { ok = false, error = "Không tìm thấy bên ký được chọn." });
            targets.Add(found);
        }
        else if (!string.IsNullOrWhiteSpace(req?.OverrideEmail))
        {
            var refParty = c.Parties.FirstOrDefault(p => !p.HasSigned) ?? c.Parties.FirstOrDefault();
            targets.Add(new ContractParty
            {
                Id = refParty?.Id ?? 0,
                ContractId = c.Id,
                Name = req.OverrideName ?? refParty?.Name ?? "Đối tác ký hợp đồng",
                CustomerName = refParty?.CustomerName,
                RepresentName = req.OverrideName ?? refParty?.RepresentName,
                PartyCode = refParty?.PartyCode ?? "PARTY_B",
                Email = req.OverrideEmail.Trim(),
                UserToken = refParty?.UserToken ?? c.Code,
                AccessKey = refParty?.AccessKey
            });
        }
        else
        {
            targets.AddRange(c.Parties.Where(p => !string.IsNullOrWhiteSpace(p.Email ?? p.UserEmail)));
        }

        if (targets.Count == 0)
            return BadRequest(new { ok = false, error = "Không có bên tham gia nào có địa chỉ Email hợp lệ để gửi." });

        var results = new List<object>();
        var delivered = 0;
        var failed = 0;
        var configRequired = false;
        string? firstError = null;
        string lastProvider = "BREVO_API_V3";

        foreach (var p in targets)
        {
            var effectiveParty = !string.IsNullOrWhiteSpace(req?.OverrideEmail) && req.PartyId is > 0
                ? new ContractParty
                {
                    Id = p.Id,
                    ContractId = p.ContractId,
                    Name = p.Name,
                    CustomerName = p.CustomerName,
                    RepresentName = p.RepresentName,
                    PartyCode = p.PartyCode,
                    Email = req.OverrideEmail.Trim(),
                    UserEmail = p.UserEmail,
                    UserToken = p.UserToken,
                    AccessKey = p.AccessKey
                }
                : p;

            var res = await emailSvc.SendContractSigningInviteAsync(c, effectiveParty, baseUrl, req?.Note, ct);
            lastProvider = res.Provider;
            if (res.Success) delivered++;
            else
            {
                failed++;
                configRequired |= res.ConfigRequired;
                firstError ??= res.Message;
            }

            db.ContractSendHists.Add(new ContractSendHist
            {
                ContractId = c.Id,
                ContractCode = c.Code,
                PartyCode = effectiveParty.PartyCode,
                PartyName = effectiveParty.CustomerName ?? effectiveParty.Name,
                UserName = effectiveParty.RepresentName ?? effectiveParty.Name,
                UserToken = effectiveParty.UserToken ?? c.Code,
                ChannelType = "EMAIL",
                BulletinType = "CONTRACT",
                InfoReceive = effectiveParty.Email ?? effectiveParty.UserEmail ?? "",
                DTimeSend = DateTime.Now,
                FlagActive = res.Success,
                RefCode00 = res.MessageId ?? res.Provider,
                Remark = res.Success
                    ? $"Brevo OK ({res.MessageId})"
                    : $"Gửi thất bại ({res.Provider}): {res.Message}"
            });

            results.Add(new
            {
                partyId = effectiveParty.Id,
                partyName = effectiveParty.Name,
                toEmail = effectiveParty.Email ?? effectiveParty.UserEmail,
                ok = res.Success,
                res.Provider,
                res.MessageId,
                res.StatusCode,
                message = res.Message
            });
        }

        await db.SaveChangesAsync(ct);

        if (delivered == 0)
        {
            return StatusCode(configRequired ? 400 : 502, new
            {
                ok = false,
                error = firstError ?? "Không gửi được email nào qua Brevo.",
                sentCount = delivered,
                failedCount = failed,
                provider = lastProvider,
                configRequired,
                results
            });
        }

        return Ok(new
        {
            ok = true,
            msg = failed == 0
                ? $"Đã gửi thành công {delivered} email mời ký hợp đồng qua {lastProvider}."
                : $"Đã gửi {delivered} email thành công, {failed} email thất bại.",
            sentCount = delivered,
            failedCount = failed,
            provider = lastProvider,
            results
        });
    }
}

public sealed class TestEmailReq
{
    public string? ToEmail { get; set; }
    public string? ToName { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
}

public sealed class SendContractEmailReq
{
    public int? PartyId { get; set; }
    public string? OverrideEmail { get; set; }
    public string? OverrideName { get; set; }
    public string? Note { get; set; }
}
