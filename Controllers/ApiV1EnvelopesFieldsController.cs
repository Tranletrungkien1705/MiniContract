using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Endpoints;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

public sealed record RoutingOrderPartyInput(int PartyId, int SignOrder);

public sealed record UpdateRoutingOrderRequest(
    string? SigningMode,
    List<RoutingOrderPartyInput>? Parties,
    string? Note = null);

public sealed record RemindPendingEnvelopeRequest(
    List<int>? PartyIds = null,
    string? Channel = "EMAIL",
    string? Message = null);

public sealed record TemplateBulkSendRequest(
    string? Title,
    string CsvText,
    int? ReminderIntervalHours = 24,
    int? ExpiresInDays = 7,
    bool DispatchImmediately = true);

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1EnvelopesFieldsController(
    IContractSignatureFieldsService fieldsSvc,
    AppDbContext db,
    ITenantContext tenant,
    IConfiguration cfg) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? "legal-ops";

    [HttpGet("envelopes/{id:int}/fields")]
    [HttpGet("contracts/{id:int}/signature-fields")]
    public async Task<IActionResult> GetFields(int id, CancellationToken ct)
    {
        var data = await fieldsSvc.GetFieldsAsync(id, ct);
        return data == null ? NotFound(new { error = "Không tìm thấy hợp đồng." }) : Ok(data);
    }

    [HttpPut("envelopes/{id:int}/fields")]
    [HttpPut("contracts/{id:int}/signature-fields")]
    public async Task<IActionResult> SaveFields(int id, [FromBody] SaveDocumentSignatureFieldsRequest req, CancellationToken ct)
    {
        var (ok, msg, data) = await fieldsSvc.SaveFieldsAsync(id, req, Actor(), ct);
        return ok ? Ok(data) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("envelopes/{id:int}/apply-signed-fields")]
    [HttpPost("contracts/{id:int}/apply-signed-fields")]
    public async Task<IActionResult> ApplySignedFields(int id, [FromBody] ApplySignedFieldsRequest? req, CancellationToken ct)
    {
        var (ok, msg, data, _) = await fieldsSvc.ApplySignedFieldsAsync(id, req, Actor(), ct);
        return ok ? Ok(data) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("envelopes/{id:int}/signed-fields.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> DownloadSignedFieldsPdf(int id, CancellationToken ct)
    {
        var pdfBytes = await fieldsSvc.RenderSignedFieldsPdfAsync(id, ct);
        if (pdfBytes == null) return NotFound(new { error = "Không tìm thấy hợp đồng." });
        return File(pdfBytes, "application/pdf", $"HopDong-{id}-signed-fields.pdf");
    }

    [HttpGet("envelopes/{id:int}/routing-order")]
    public async Task<IActionResult> GetRoutingOrder(int id, CancellationToken ct)
    {
        var contract = await db.Contracts
            .AsNoTracking()
            .Include(c => c.Parties)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
            return NotFound(new { ok = false, error = "Không tìm thấy hợp đồng." });

        var mode = string.IsNullOrWhiteSpace(contract.SigningMode)
            ? (contract.FlagCheckOrderSign ? "SEQUENTIAL" : "PARALLEL")
            : contract.SigningMode;
        var ordered = contract.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList();
        var nextUnsigned = ordered.FirstOrDefault(p => !p.HasSigned);

        return Ok(new
        {
            contractId = contract.Id,
            contractCode = contract.Code,
            signingMode = mode,
            flagCheckOrderSign = contract.FlagCheckOrderSign,
            parties = ordered.Select(p => new
            {
                partyId = p.Id,
                p.Name,
                p.CustomerName,
                p.Email,
                p.PartyCode,
                role = p.Role.ToString(),
                p.SignOrder,
                p.HasSigned,
                p.SignedAt,
                p.ContractPartyStatus,
                isCurrentTurn = !p.HasSigned && (mode == "PARALLEL" || nextUnsigned?.Id == p.Id)
            }).ToList()
        });
    }

    [HttpPut("envelopes/{id:int}/routing-order")]
    public async Task<IActionResult> UpdateRoutingOrder(
        int id,
        [FromBody] UpdateRoutingOrderRequest req,
        CancellationToken ct)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
            return NotFound(new { ok = false, error = "Không tìm thấy hợp đồng." });

        var mode = string.IsNullOrWhiteSpace(req?.SigningMode)
            ? (string.IsNullOrWhiteSpace(contract.SigningMode) ? "SEQUENTIAL" : contract.SigningMode)
            : req.SigningMode.Trim().ToUpperInvariant();
        if (mode is not ("SEQUENTIAL" or "PARALLEL"))
            return BadRequest(new { ok = false, error = "SigningMode phải là SEQUENTIAL hoặc PARALLEL." });

        contract.SigningMode = mode;
        contract.FlagCheckOrderSign = mode == "SEQUENTIAL";
        contract.UpdatedAt = DateTime.UtcNow;

        if (req?.Parties is { Count: > 0 })
        {
            var byId = contract.Parties.ToDictionary(p => p.Id);
            foreach (var item in req.Parties)
            {
                if (item.SignOrder < 1)
                    return BadRequest(new { ok = false, error = "Thứ tự ký (SignOrder) phải lớn hơn hoặc bằng 1." });
                if (byId.TryGetValue(item.PartyId, out var party))
                    party.SignOrder = item.SignOrder;
            }
        }

        var actor = Actor();
        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            OrgId = contract.OrgId,
            ContractId = contract.Id,
            ContractCode = contract.Code,
            FromStage = contract.WorkflowStage,
            ToStage = contract.WorkflowStage,
            SigningMode = mode,
            Action = "ROUTING_ORDER_UPDATED",
            Actor = actor,
            Note = string.IsNullOrWhiteSpace(req?.Note)
                ? $"Cập nhật thứ tự ký ({mode}) cho {contract.Parties.Count} bên."
                : req!.Note!.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);

        var ordered = contract.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList();
        return Ok(new
        {
            ok = true,
            msg = $"Đã lưu thứ tự ký ({mode}) cho hợp đồng {contract.DisplayNo}.",
            contractId = contract.Id,
            signingMode = mode,
            flagCheckOrderSign = contract.FlagCheckOrderSign,
            parties = ordered.Select(p => new
            {
                partyId = p.Id,
                p.Name,
                p.Email,
                p.PartyCode,
                role = p.Role.ToString(),
                p.SignOrder,
                p.HasSigned
            }).ToList()
        });
    }

    [HttpPost("envelopes/{id:int}/remind-pending")]
    public async Task<IActionResult> RemindPending(
        int id,
        [FromBody] RemindPendingEnvelopeRequest? req = null,
        CancellationToken ct = default)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
            return NotFound(new { ok = false, error = "Không tìm thấy hợp đồng." });

        var pending = contract.Parties
            .Where(p => !p.HasSigned)
            .OrderBy(p => p.SignOrder)
            .ThenBy(p => p.Id)
            .ToList();

        if (req?.PartyIds is { Count: > 0 })
        {
            var filter = req.PartyIds.ToHashSet();
            pending = pending.Where(p => filter.Contains(p.Id)).ToList();
        }

        if (pending.Count == 0)
            return BadRequest(new { ok = false, error = "Không có bên nào đang chờ ký để gửi nhắc." });

        var channel = string.IsNullOrWhiteSpace(req?.Channel) ? "EMAIL" : req!.Channel!.Trim().ToUpperInvariant();
        var actor = Actor();
        var now = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(req?.Message)
            ? $"Nhắc ký hợp đồng {contract.DisplayNo} qua {channel}."
            : req!.Message!.Trim();

        foreach (var p in pending)
        {
            p.SendEmailDTimeUTC = now;
            p.SendEmailBy = actor;
            db.ContractSendHists.Add(new ContractSendHist
            {
                OrgId = contract.OrgId,
                ContractId = contract.Id,
                ContractCode = contract.Code,
                PartyCode = p.PartyCode,
                UserToken = p.UserToken,
                UserName = p.UserNameSign ?? p.RepresentName ?? p.Name,
                DTimeSend = now,
                ChannelType = channel,
                BulletinType = "REMIND",
                InfoReceive = p.Email ?? p.Phone ?? p.Name,
                PartyName = p.CustomerName ?? p.Name,
                FlagActive = true,
                Remark = note,
                LUBy = actor,
                UpdatedAt = now
            });
        }

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            OrgId = contract.OrgId,
            ContractId = contract.Id,
            ContractCode = contract.Code,
            FromStage = contract.WorkflowStage,
            ToStage = contract.WorkflowStage,
            SigningMode = contract.SigningMode,
            Action = "REMIND_PENDING",
            Actor = actor,
            Note = $"Đã gửi nhắc ký tới {pending.Count} bên chưa ký ({channel}).",
            CreatedAtUtc = now
        });

        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            ok = true,
            msg = $"Đã gửi nhắc ký tới {pending.Count} bên chưa ký.",
            remindedCount = pending.Count,
            recipients = pending.Select(p => new { p.Id, p.Name, p.Email, p.SignOrder }).ToList()
        });
    }

    [HttpPost("templates/{id:int}/bulk-send")]
    public async Task<IActionResult> BulkSendFromTemplate(
        int id,
        [FromBody] TemplateBulkSendRequest req,
        CancellationToken ct = default)
    {
        var template = await db.TempContracts
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (template is null)
            return NotFound(new { ok = false, error = $"Không tìm thấy mẫu hợp đồng #{id}." });

        if (req is null || string.IsNullOrWhiteSpace(req.CsvText))
            return BadRequest(new { ok = false, error = "Cần nhập dữ liệu CSV người nhận." });

        var connStr = Environment.GetEnvironmentVariable("CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? cfg.GetConnectionString("DefaultConnection")
            ?? "Data Source=minicontract.db";

        var batchReq = new BulkEnvelopeEndpoints.ImportCsvBatchRequest(
            Title: string.IsNullOrWhiteSpace(req.Title) ? $"Gửi hàng loạt theo mẫu {template.TContracName}" : req.Title.Trim(),
            TemplateCode: template.TContractCode,
            Category: "Mẫu HĐ",
            CsvText: req.CsvText,
            CreatedBy: Actor(),
            ReminderIntervalHours: req.ReminderIntervalHours,
            ExpiresAt: null,
            ExpiresInDays: req.ExpiresInDays);

        var (ok, payload) = await BulkEnvelopeEndpoints.ImportCsvBatchCoreAsync(
            connStr,
            tenant.OrgId,
            batchReq,
            Actor(),
            req.DispatchImmediately,
            ct);

        return ok ? Ok(payload) : BadRequest(payload);
    }
}
