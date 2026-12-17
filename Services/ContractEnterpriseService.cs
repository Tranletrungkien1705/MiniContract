using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed class WorkflowTransitionReq
{
    public string TargetStage { get; set; } = "LegalReview"; // Draft | LegalReview | WaitingPartyA | WaitingPartyB
    public string? SigningMode { get; set; } // SEQUENTIAL | PARALLEL
    public string? Note { get; set; }
}

public sealed class ProSignPartyReq
{
    public int PartyId { get; set; }
    public SignMethod Method { get; set; } = SignMethod.DigitalCertificate;
    public string? OtpCode { get; set; }
    public string? SigningMode { get; set; } // optional override on draft/waiting
}

public sealed class AmendContractReq
{
    public string? Title { get; set; }
    public string? BodyAppend { get; set; }
    public decimal? NewValue { get; set; }
    public DateTime? NewEffDateEnd { get; set; }
    public string? Reason { get; set; }
}

public sealed class TerminateContractReq
{
    public string TargetStage { get; set; } = "Terminated"; // Terminated | Expired
    public string? Reason { get; set; }
}

public sealed class RenewContractReq
{
    public DateTime? NewEffDateStart { get; set; }
    public DateTime? NewEffDateEnd { get; set; }
    public decimal? NewValue { get; set; }
    public string? Note { get; set; }
}

public sealed class ClauseVersionCreateReq
{
    public string ClauseCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "GENERAL";
    public string Body { get; set; } = "";
    public string? ChangeSummary { get; set; }
    public DateTime? EffectiveFrom { get; set; }
}

public sealed record RenewalAlertRow(
    int ContractId,
    string Code,
    string? ContractNo,
    string Title,
    string WorkflowStage,
    DateTime? EffDateEnd,
    int DaysRemaining,
    string Bucket,
    decimal Value,
    string CurrencyCode,
    List<string> PartyNames);

public sealed record RenewalDashboardSummary(
    int ExpiredCount,
    int Within30DaysCount,
    int Within60DaysCount,
    int Within90DaysCount,
    decimal TotalAtRiskValue,
    Dictionary<string, int> WorkflowStageCounts,
    List<RenewalAlertRow> Alerts);

public interface IContractEnterpriseService
{
    Task<List<object>> ListWorkflowContractsAsync(string? workflowStage, string? signingMode, string? q);
    Task<List<ContractWorkflowAudit>> GetWorkflowAuditsAsync(int contractId);
    Task<(bool ok, string msg, Contract? data)> TransitionWorkflowStageAsync(int contractId, WorkflowTransitionReq req, string actor);
    Task<(bool ok, string msg, Contract? data)> SignPartyWithModeAsync(int contractId, ProSignPartyReq req, string actor);
    Task<(bool ok, string msg, Contract? amendment)> AmendContractAsync(int contractId, AmendContractReq req, string actor);
    Task<(bool ok, string msg)> TerminateOrExpireContractAsync(int contractId, TerminateContractReq req, string actor);

    Task<RenewalDashboardSummary> GetRenewalExpiryDashboardAsync(int horizonDays = 90);
    Task<(bool ok, string msg, Contract? renewed)> RenewContractAsync(int contractId, RenewContractReq req, string actor);

    Task<(ESignBatchResult result, ContractBulkSignAudit audit)> ExecuteBulkSignWithAuditAsync(ESignMultiInput input, bool isRemote, string actor);
    Task<List<ContractBulkSignAudit>> ListBulkSignAuditsAsync(string? q);

    Task<List<ContractClauseTemplate>> ListClauseTemplatesAsync(string? category, string? q, bool currentOnly = false);
    Task<(bool ok, string msg, ContractClauseTemplate? data)> CreateClauseVersionAsync(ClauseVersionCreateReq req, string actor);
}

public class ContractEnterpriseService(AppDbContext db, IContractService contractSvc) : IContractEnterpriseService
{
    private static string ResolveEffectiveStage(Contract c)
    {
        if (!string.IsNullOrWhiteSpace(c.WorkflowStage) && c.WorkflowStage != "Draft")
            return c.WorkflowStage;
        if (c.Status == ContractStatus.Completed) return "FullyExecuted";
        if (c.Status == ContractStatus.Cancelled) return "Terminated";
        if (c.Status == ContractStatus.PartiallySigned) return "WaitingPartyB";
        if (c.Status == ContractStatus.Sent) return c.Parties.Any(p => p.Role == PartyRole.PartyA && p.HasSigned) ? "WaitingPartyB" : "WaitingPartyA";
        return string.IsNullOrWhiteSpace(c.WorkflowStage) ? "Draft" : c.WorkflowStage;
    }

    public async Task<List<object>> ListWorkflowContractsAsync(string? workflowStage, string? signingMode, string? q)
    {
        var list = await db.Contracts
            .AsNoTracking()
            .Include(c => c.Parties)
            .Include(c => c.Type)
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        var projected = list.Select(c => new
        {
            c.Id,
            c.Code,
            c.ContractNo,
            c.Title,
            typeName = c.Type?.Name ?? "—",
            c.Value,
            c.CurrencyCode,
            status = (int)c.Status,
            workflowStage = ResolveEffectiveStage(c),
            signingMode = string.IsNullOrWhiteSpace(c.SigningMode) ? (c.FlagCheckOrderSign ? "SEQUENTIAL" : "PARALLEL") : c.SigningMode,
            c.LegalReviewedBy,
            c.LegalReviewedAt,
            c.LegalReviewNote,
            c.AmendmentNo,
            c.AmendedFromContractId,
            c.TerminationReason,
            c.EffDateStart,
            c.EffDateEnd,
            parties = c.Parties.OrderBy(p => p.SignOrder).Select(p => new
            {
                p.Id,
                p.Name,
                p.CustomerName,
                p.PartyCode,
                role = (int)p.Role,
                p.SignOrder,
                p.HasSigned,
                p.SignedAt
            }).ToList()
        }).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(workflowStage))
            projected = projected.Where(x => string.Equals(x.workflowStage, workflowStage.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(signingMode))
            projected = projected.Where(x => string.Equals(x.signingMode, signingMode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            projected = projected.Where(x => x.Code.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || (x.ContractNo != null && x.ContractNo.Contains(kw, StringComparison.OrdinalIgnoreCase))
                || x.Title.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        return projected.Select(x => (object)x).ToList();
    }

    public async Task<List<ContractWorkflowAudit>> GetWorkflowAuditsAsync(int contractId)
        => await db.ContractWorkflowAudits.AsNoTracking()
            .Where(a => a.ContractId == contractId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync();

    public async Task<(bool ok, string msg, Contract? data)> TransitionWorkflowStageAsync(int contractId, WorkflowTransitionReq req, string actor)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", null);

        var cur = ResolveEffectiveStage(c);
        var next = (req.TargetStage ?? "").Trim();
        var mode = string.IsNullOrWhiteSpace(req.SigningMode) ? c.SigningMode : req.SigningMode.Trim().ToUpperInvariant();
        if (mode is not ("SEQUENTIAL" or "PARALLEL")) mode = "SEQUENTIAL";

        if (cur is "Terminated" or "Expired" or "FullyExecuted")
            return (false, $"Hợp đồng đang ở trạng thái '{cur}', không thể chuyển sang '{next}'.", c);

        if (next == "LegalReview")
        {
            if (cur != "Draft") return (false, "Chỉ hợp đồng Draft mới có thể trình Thẩm định Pháp chế (LegalReview).", c);
            c.WorkflowStage = "LegalReview";
            c.SigningMode = mode;
            c.FlagCheckOrderSign = mode == "SEQUENTIAL";
        }
        else if (next is "WaitingPartyA" or "WaitingPartyB")
        {
            if (cur is not ("LegalReview" or "Draft"))
                return (false, $"Không thể phê duyệt phát hành ký từ trạng thái '{cur}'.", c);
            c.LegalReviewedBy = actor;
            c.LegalReviewedAt = DateTime.UtcNow;
            c.LegalReviewNote = req.Note?.Trim() ?? "Phê duyệt pháp chế — mở luồng ký kết";
            c.SigningMode = mode;
            c.FlagCheckOrderSign = mode == "SEQUENTIAL";
            c.WorkflowStage = next;
            foreach (var pt in c.Parties.Where(x => !x.HasSigned && string.Equals(x.UserSignStatus, "NONE", StringComparison.OrdinalIgnoreCase)))
                pt.UserSignStatus = "PENDING";
            if (c.Status == ContractStatus.Draft)
            {
                c.Status = ContractStatus.Sent;
                c.SentAt ??= DateTime.Now;
            }
        }
        else if (next == "Draft")
        {
            c.WorkflowStage = "Draft";
            c.LegalReviewedBy = actor;
            c.LegalReviewNote = req.Note?.Trim() ?? "Yêu cầu chỉnh sửa lại bản thảo";
        }
        else
        {
            return (false, $"Trạng thái đích '{next}' không hợp lệ.", c);
        }

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            ContractId = c.Id,
            ContractCode = c.Code,
            FromStage = cur,
            ToStage = c.WorkflowStage,
            SigningMode = c.SigningMode,
            Action = "WORKFLOW_TRANSITION",
            Actor = actor,
            Note = req.Note?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return (true, $"Đã chuyển hợp đồng {c.Code} từ '{cur}' -> '{c.WorkflowStage}' ({c.SigningMode}).", c);
    }

    public async Task<(bool ok, string msg, Contract? data)> SignPartyWithModeAsync(int contractId, ProSignPartyReq req, string actor)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", null);

        var party = c.Parties.FirstOrDefault(p => p.Id == req.PartyId);
        if (party == null) return (false, "Không tìm thấy bên tham gia ký.", c);
        if (party.HasSigned) return (false, $"Bên {party.Name} đã ký trước đó.", c);

        var curStage = ResolveEffectiveStage(c);
        if (curStage is "Terminated" or "Expired" or "FullyExecuted")
            return (false, $"Hợp đồng đang ở trạng thái '{curStage}', không thể ký thêm.", c);

        if (!string.IsNullOrWhiteSpace(req.SigningMode))
        {
            c.SigningMode = req.SigningMode.Trim().ToUpperInvariant() == "PARALLEL" ? "PARALLEL" : "SEQUENTIAL";
            c.FlagCheckOrderSign = c.SigningMode == "SEQUENTIAL";
        }

        if (c.SigningMode == "SEQUENTIAL")
        {
            var blocking = c.Parties
                .Where(p => !p.HasSigned && p.SignOrder < party.SignOrder)
                .OrderBy(p => p.SignOrder)
                .FirstOrDefault();
            if (blocking != null)
                return (false, $"Chế độ Ký tuần tự (SEQUENTIAL): Phải đợi bên '{blocking.Name}' (Thứ tự #{blocking.SignOrder}) ký trước bên '{party.Name}' (#{party.SignOrder}).", c);
        }

        if (string.Equals(party.UserSignStatus, "NONE", StringComparison.OrdinalIgnoreCase))
            party.UserSignStatus = "PENDING";

        // Bảo đảm hợp đồng ở trạng thái cho phép SignPartyInternalAsync (Sent / PartiallySigned)
        if (c.Status == ContractStatus.Draft)
        {
            c.Status = ContractStatus.Sent;
            c.SentAt ??= DateTime.Now;
            await db.SaveChangesAsync();
        }
        else
        {
            await db.SaveChangesAsync();
        }

        var signRes = req.Method == SignMethod.Otp
            ? await contractSvc.SignOtpAsync(contractId, req.PartyId, req.OtpCode ?? "")
            : await contractSvc.SignCksAsync(contractId, req.PartyId);
        if (!signRes.ok) return (false, signRes.msg, c);

        var updated = await db.Contracts.Include(x => x.Parties).FirstAsync(x => x.Id == contractId);
        var prevStage = curStage;
        if (updated.Parties.All(p => p.HasSigned))
            updated.WorkflowStage = "FullyExecuted";
        else if (updated.Parties.Any(p => p.Role == PartyRole.PartyA && p.HasSigned))
            updated.WorkflowStage = "WaitingPartyB";
        else
            updated.WorkflowStage = "WaitingPartyA";

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            ContractId = updated.Id,
            ContractCode = updated.Code,
            FromStage = prevStage,
            ToStage = updated.WorkflowStage,
            SigningMode = updated.SigningMode,
            Action = $"SIGN_PARTY_{party.PartyCode ?? party.Role.ToString()}",
            Actor = actor,
            Note = $"{party.Name} ký bằng {req.Method}",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return (true, $"Bên {party.Name} đã ký thành công -> Trạng thái quy trình: {updated.WorkflowStage}.", updated);
    }

    public async Task<(bool ok, string msg, Contract? amendment)> AmendContractAsync(int contractId, AmendContractReq req, string actor)
    {
        var parent = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == contractId);
        if (parent == null) return (false, "Không tìm thấy hợp đồng gốc.", null);

        var revNo = await db.Contracts.CountAsync(c => c.AmendedFromContractId == parent.Id) + 1;
        var nextCode = $"{parent.Code}-PL{revNo:D2}";
        while (await db.Contracts.AnyAsync(c => c.Code == nextCode))
            nextCode += "R";

        var annex = new Contract
        {
            Code = nextCode,
            ContractNo = $"{parent.DisplayNo}/PL-{revNo:D2}",
            ContractRefNo = parent.DisplayNo,
            Title = string.IsNullOrWhiteSpace(req.Title) ? $"Phụ lục sửa đổi #{revNo} — {parent.Title}" : req.Title.Trim(),
            TypeId = parent.TypeId,
            Body = string.IsNullOrWhiteSpace(req.BodyAppend) ? parent.Body : $"{parent.Body}\n\n[ĐIỀU KHOẢN SỬA ĐỔI #{revNo}]: {req.BodyAppend.Trim()}",
            Value = req.NewValue ?? parent.Value,
            CurrencyCode = parent.CurrencyCode,
            CurrencyName = parent.CurrencyName,
            CurrencyRate = parent.CurrencyRate,
            ValExchange = (req.NewValue ?? parent.Value) * parent.CurrencyRate,
            Status = ContractStatus.Draft,
            WorkflowStage = "Draft",
            SigningMode = parent.SigningMode,
            FlagContractAnnex = true,
            FlagCheckOrderSign = parent.SigningMode == "SEQUENTIAL",
            AmendedFromContractId = parent.Id,
            AmendmentNo = revNo,
            ContractDate = DateTime.Today,
            EffDateStart = DateTime.Today,
            EffDateEnd = req.NewEffDateEnd ?? parent.EffDateEnd,
            ChannelTypeContract = parent.ChannelTypeContract ?? "EMAIL",
            ChannelTypeOTP = parent.ChannelTypeOTP ?? "EMAIL",
            Note = req.Reason?.Trim() ?? $"Sửa đổi bổ sung từ hợp đồng {parent.Code}",
            CreatedBy = actor
        };

        foreach (var p in parent.Parties.OrderBy(x => x.SignOrder))
        {
            annex.Parties.Add(new ContractParty
            {
                PartyCode = p.PartyCode,
                Name = p.Name,
                CustomerName = p.CustomerName,
                CustomerCode = p.CustomerCode,
                TaxCode = p.TaxCode,
                Email = p.Email,
                Phone = p.Phone,
                Role = p.Role,
                SignOrder = p.SignOrder,
                HasSigned = false,
                ContractPartyStatus = "PENDING",
                UserSignStatus = "PENDING",
                FlagOrgCreate = p.FlagOrgCreate
            });
        }

        var prevStage = ResolveEffectiveStage(parent);
        parent.WorkflowStage = "Amended";
        db.Contracts.Add(annex);
        await db.SaveChangesAsync();

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            ContractId = parent.Id,
            ContractCode = parent.Code,
            FromStage = prevStage,
            ToStage = "Amended",
            SigningMode = parent.SigningMode,
            Action = "AMEND_CONTRACT",
            Actor = actor,
            Note = $"Ban hành phụ lục sửa đổi {annex.Code}: {req.Reason}",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return (true, $"Đã lập Phụ lục sửa đổi {annex.Code} từ HĐ {parent.Code}.", annex);
    }

    public async Task<(bool ok, string msg)> TerminateOrExpireContractAsync(int contractId, TerminateContractReq req, string actor)
    {
        var c = await db.Contracts.FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");

        var stage = string.Equals(req.TargetStage, "Expired", StringComparison.OrdinalIgnoreCase) ? "Expired" : "Terminated";
        var prev = ResolveEffectiveStage(c);

        c.WorkflowStage = stage;
        c.EffStatus = EffStatus.Finished;
        c.FinishedAt = DateTime.Now;
        c.TerminationReason = string.IsNullOrWhiteSpace(req.Reason) ? $"Chuyển sang {stage} theo quy trình quản trị" : req.Reason.Trim();
        if (stage == "Terminated" && c.Status != ContractStatus.Completed)
            c.Status = ContractStatus.Cancelled;

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            ContractId = c.Id,
            ContractCode = c.Code,
            FromStage = prev,
            ToStage = stage,
            SigningMode = c.SigningMode,
            Action = $"MARK_{stage.ToUpperInvariant()}",
            Actor = actor,
            Note = c.TerminationReason,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return (true, $"Đã chuyển hợp đồng {c.Code} sang trạng thái {stage}.");
    }

    public async Task<RenewalDashboardSummary> GetRenewalExpiryDashboardAsync(int horizonDays = 90)
    {
        var today = DateTime.Today;
        var contracts = await db.Contracts.AsNoTracking()
            .Include(c => c.Parties)
            .ToListAsync();

        var stageCounts = contracts
            .GroupBy(ResolveEffectiveStage)
            .ToDictionary(g => g.Key, g => g.Count());

        var alerts = new List<RenewalAlertRow>();
        foreach (var c in contracts.Where(x => x.EffDateEnd.HasValue))
        {
            var stage = ResolveEffectiveStage(c);
            if (stage is "Terminated" or "Amended") continue;

            var daysLeft = (c.EffDateEnd!.Value.Date - today).Days;
            if (daysLeft > horizonDays) continue;

            var bucket = daysLeft < 0 ? "EXPIRED"
                : daysLeft <= 30 ? "0_30_DAYS"
                : daysLeft <= 60 ? "31_60_DAYS"
                : "61_90_DAYS";

            alerts.Add(new RenewalAlertRow(
                c.Id,
                c.Code,
                c.ContractNo,
                c.Title,
                stage,
                c.EffDateEnd,
                daysLeft,
                bucket,
                c.Value,
                c.CurrencyCode,
                c.Parties.OrderBy(p => p.SignOrder).Select(p => p.CustomerName ?? p.Name).ToList()));
        }

        alerts = alerts.OrderBy(a => a.DaysRemaining).ToList();
        return new RenewalDashboardSummary(
            ExpiredCount: alerts.Count(a => a.Bucket == "EXPIRED"),
            Within30DaysCount: alerts.Count(a => a.Bucket == "0_30_DAYS"),
            Within60DaysCount: alerts.Count(a => a.Bucket == "31_60_DAYS"),
            Within90DaysCount: alerts.Count(a => a.Bucket == "61_90_DAYS"),
            TotalAtRiskValue: alerts.Sum(a => a.Value),
            WorkflowStageCounts: stageCounts,
            Alerts: alerts);
    }

    public async Task<(bool ok, string msg, Contract? renewed)> RenewContractAsync(int contractId, RenewContractReq req, string actor)
    {
        var orig = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == contractId);
        if (orig == null) return (false, "Không tìm thấy hợp đồng cần gia hạn.", null);

        var start = req.NewEffDateStart ?? DateTime.Today;
        var end = req.NewEffDateEnd ?? start.AddYears(1);
        if (end <= start) return (false, "Ngày hết hiệu lực mới phải lớn hơn ngày bắt đầu hiệu lực.", null);

        var code = $"{orig.Code}-GH{DateTime.Now:yyMM}";
        while (await db.Contracts.AnyAsync(c => c.Code == code))
            code += Random.Shared.Next(1, 9);

        var renewed = new Contract
        {
            Code = code,
            ContractNo = $"{orig.DisplayNo}-GH",
            ContractRefNo = orig.DisplayNo,
            Title = $"[Gia hạn] {orig.Title}",
            TypeId = orig.TypeId,
            Body = orig.Body,
            Value = req.NewValue ?? orig.Value,
            CurrencyCode = orig.CurrencyCode,
            CurrencyName = orig.CurrencyName,
            CurrencyRate = orig.CurrencyRate,
            ValExchange = (req.NewValue ?? orig.Value) * orig.CurrencyRate,
            Status = ContractStatus.Draft,
            WorkflowStage = "Draft",
            SigningMode = orig.SigningMode,
            FlagCheckOrderSign = orig.SigningMode == "SEQUENTIAL",
            ContractDate = DateTime.Today,
            EffDateStart = start,
            EffDateEnd = end,
            ChannelTypeContract = orig.ChannelTypeContract ?? "EMAIL",
            ChannelTypeOTP = orig.ChannelTypeOTP ?? "EMAIL",
            Note = req.Note?.Trim() ?? $"Gia hạn tự động từ HĐ {orig.Code}",
            CreatedBy = actor
        };
        foreach (var p in orig.Parties.OrderBy(x => x.SignOrder))
        {
            renewed.Parties.Add(new ContractParty
            {
                PartyCode = p.PartyCode,
                Name = p.Name,
                CustomerName = p.CustomerName,
                CustomerCode = p.CustomerCode,
                TaxCode = p.TaxCode,
                Email = p.Email,
                Phone = p.Phone,
                Role = p.Role,
                SignOrder = p.SignOrder,
                HasSigned = false,
                ContractPartyStatus = "PENDING",
                UserSignStatus = "PENDING",
                FlagOrgCreate = p.FlagOrgCreate
            });
        }
        db.Contracts.Add(renewed);
        await db.SaveChangesAsync();

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            ContractId = renewed.Id,
            ContractCode = renewed.Code,
            FromStage = "None",
            ToStage = "Draft",
            SigningMode = renewed.SigningMode,
            Action = "RENEW_CONTRACT",
            Actor = actor,
            Note = $"Tạo HĐ gia hạn mới từ {orig.Code} (hiệu lực {start:dd/MM/yyyy} - {end:dd/MM/yyyy})",
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return (true, $"Đã tạo Hợp đồng gia hạn {renewed.Code} đến {end:dd/MM/yyyy}.", renewed);
    }

    public async Task<(ESignBatchResult result, ContractBulkSignAudit audit)> ExecuteBulkSignWithAuditAsync(ESignMultiInput input, bool isRemote, string actor)
    {
        var res = await contractSvc.ApprovedSignAndSendMessageBatchAsync(input, isRemote);
        var codes = await db.Contracts.AsNoTracking()
            .Where(c => input.ContractIds.Contains(c.Id))
            .Select(c => c.Code)
            .ToListAsync();

        var audit = new ContractBulkSignAudit
        {
            BatchGuid = res.BatchGuid,
            SignMode = isRemote ? "REMOTE" : (string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant()),
            TotalContracts = res.TotalContract,
            SuccessCount = res.SuccessContract,
            FailedCount = res.FailedContract,
            Actor = actor,
            CertSerial = input.SerialNumberCA ?? "AUTO-CA-2026",
            ContractCodesSummary = string.Join(", ", codes.Take(10)),
            ExecutedAtUtc = DateTime.UtcNow
        };
        db.ContractBulkSignAudits.Add(audit);
        await db.SaveChangesAsync();
        return (res, audit);
    }

    public async Task<List<ContractBulkSignAudit>> ListBulkSignAuditsAsync(string? q)
    {
        var query = db.ContractBulkSignAudits.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            query = query.Where(a => a.BatchGuid.Contains(kw) || a.SignMode.Contains(kw) || a.Actor.Contains(kw)
                || (a.CertSerial != null && a.CertSerial.Contains(kw))
                || (a.ContractCodesSummary != null && a.ContractCodesSummary.Contains(kw)));
        }
        return await query.AsNoTracking().OrderByDescending(a => a.ExecutedAtUtc).Take(200).ToListAsync();
    }

    public async Task<List<ContractClauseTemplate>> ListClauseTemplatesAsync(string? category, string? q, bool currentOnly = false)
    {
        var query = db.ContractClauseTemplates.AsNoTracking().AsQueryable();
        if (currentOnly) query = query.Where(c => c.IsCurrent);
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(c => c.Category == category.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            query = query.Where(c => c.ClauseCode.Contains(kw) || c.Title.Contains(kw) || c.Body.Contains(kw));
        }
        return await query.AsNoTracking().OrderBy(c => c.ClauseCode).ThenByDescending(c => c.VersionNo).ToListAsync();
    }

    public async Task<(bool ok, string msg, ContractClauseTemplate? data)> CreateClauseVersionAsync(ClauseVersionCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.ClauseCode) || string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.Body))
            return (false, "Cần nhập đầy đủ Mã điều khoản, Tiêu đề và Nội dung.", null);

        var code = req.ClauseCode.Trim().ToUpperInvariant();
        var existing = await db.ContractClauseTemplates
            .Where(c => c.ClauseCode == code)
            .ToListAsync();

        var nextVer = existing.Count == 0 ? 1 : existing.Max(c => c.VersionNo) + 1;
        foreach (var prev in existing.Where(c => c.IsCurrent))
            prev.IsCurrent = false;

        var tpl = new ContractClauseTemplate
        {
            ClauseCode = code,
            Title = req.Title.Trim(),
            Category = string.IsNullOrWhiteSpace(req.Category) ? "GENERAL" : req.Category.Trim().ToUpperInvariant(),
            VersionNo = nextVer,
            VersionTag = $"v{nextVer}.0",
            Body = req.Body.Trim(),
            ChangeSummary = string.IsNullOrWhiteSpace(req.ChangeSummary) ? $"Phát hành phiên bản v{nextVer}.0" : req.ChangeSummary.Trim(),
            IsCurrent = true,
            EffectiveFrom = req.EffectiveFrom ?? DateTime.Today,
            Author = actor,
            CreatedAt = DateTime.UtcNow
        };
        db.ContractClauseTemplates.Add(tpl);
        await db.SaveChangesAsync();
        return (true, $"Đã phát hành điều khoản {tpl.ClauseCode} ({tpl.VersionTag}).", tpl);
    }
}
