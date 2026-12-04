using Microsoft.AspNetCore.Mvc;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API JSON cho SPA React & tích hợp 1:1 cụm lõi hợp đồng (InfoDetail, CreateMulti, SignMulti, InfoSign).
/// DTO phẳng, giữ đủ toàn bộ cột nghiệp vụ ở cả POST/PUT lẫn GET projection.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(IContractService svc, ICache cache, ITenantContext tenant) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = $"ct:dash:{tenant.OrgId}";
        var hit = await cache.GetAsync<DashDto>(key);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }
        var d = await svc.DashboardAsync();
        var dto = new DashDto(d.Total, d.Draft, d.AwaitingSign, d.Completed, d.TotalValue,
            d.ByStatus.Select(x => new ByStatusDto(x.Status, x.Count)).ToList());
        await cache.SetAsync(key, dto, TimeSpan.FromSeconds(30));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    [HttpGet("types")]
    public async Task<IActionResult> Types()
        => Ok((await svc.TypesAsync()).Select(t => new { t.Id, t.Name, t.Code, t.BodyTemplate }));

    [HttpGet("contracts")]
    public async Task<IActionResult> Contracts([FromQuery] ContractStatus? status, [FromQuery] string? q)
        => Ok((await svc.ListAsync(status, q)).Select(ToListDto));

    [HttpGet("contracts/{id:int}")]
    public async Task<IActionResult> Contract(int id)
    {
        var c = await svc.GetAsync(id);
        return c == null ? NotFound(new { error = "Không tìm thấy hợp đồng." }) : Ok(ToDetailDto(c));
    }

    [HttpPost("contracts")]
    public async Task<IActionResult> Create([FromBody] ContractReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) return BadRequest(new { error = "Cần tiêu đề hợp đồng." });
        var parties = (r.Parties ?? new()).Where(p => !string.IsNullOrWhiteSpace(p.Name)).Select(p => new ContractParty
        {
            Name = p.Name.Trim(),
            CustomerName = string.IsNullOrWhiteSpace(p.CustomerName) ? p.Name.Trim() : p.CustomerName.Trim(),
            PartyCode = p.PartyCode,
            CustomerCodeSys = p.CustomerCodeSys,
            CustomerCode = p.CustomerCode,
            TaxCode = p.TaxCode,
            Email = p.Email,
            Phone = p.Phone,
            CustomerAddress = p.CustomerAddress,
            CustomerWebsite = p.CustomerWebsite,
            CustomerMobilePhone = p.CustomerMobilePhone,
            ZaloUserID = p.ZaloUserID,
            BankCode = p.BankCode,
            BankName = p.BankName,
            BankAccountNo = p.BankAccountNo,
            RepresentName = p.RepresentName,
            RepresentPosition = p.RepresentPosition,
            ValContract = p.ValContract,
            ValPaymented = p.ValPaymented,
            Description = p.Description,
            Remark = p.Remark,
            Role = (PartyRole)p.Role
        }).ToList();
        if (parties.Count == 0) return BadRequest(new { error = "Cần ít nhất 1 bên tham gia." });

        var contract = new Contract
        {
            ContractNo = r.ContractNo,
            ContractRefNo = r.ContractRefNo,
            TContractCode = r.TContractCode,
            TContracName = r.TContracName,
            Title = r.Title.Trim(),
            TypeId = r.TypeId,
            Body = r.Body ?? "",
            Value = r.Value,
            ValPaymented = r.ValPaymented,
            CurrencyCode = string.IsNullOrWhiteSpace(r.CurrencyCode) ? "VND" : r.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencyName = r.CurrencyName,
            CurrencyRate = r.CurrencyRate <= 0 ? 1m : r.CurrencyRate,
            ContractDate = r.ContractDate,
            EffDateStart = r.EffDateStart,
            EffDateEnd = r.EffDateEnd,
            Note = r.Note,
            ContractFileName = r.ContractFileName,
            ContractFilePath = r.ContractFilePath,
            ContractFileVersion = r.ContractFileVersion,
            FlagContractAnnex = r.FlagContractAnnex,
            FlagOrgCreate = r.FlagOrgCreate ?? true,
            FlagCreatePartnerSignFirst = r.FlagCreatePartnerSignFirst,
            FlagCheckOrderSign = r.FlagCheckOrderSign,
            FlagSysGenAccessKey = r.FlagSysGenAccessKey,
            FlagCheckOTP = r.FlagCheckOTP,
            ChannelTypeContract = string.IsNullOrWhiteSpace(r.ChannelTypeContract) ? "EMAIL" : r.ChannelTypeContract,
            ChannelTypeOTP = string.IsNullOrWhiteSpace(r.ChannelTypeOTP) ? "EMAIL" : r.ChannelTypeOTP,
            SignType = string.IsNullOrWhiteSpace(r.SignType) ? "USBTOKEN" : r.SignType,
            SolutionCodeSignature = r.SolutionCodeSignature,
            NNTFullName = r.NNTFullName,
            ContactName = r.ContactName,
            UserNameCreate = r.UserNameCreate,
            PositionCreate = r.PositionCreate,
            PhoneNoCreate = r.PhoneNoCreate,
            EMailCreate = r.EMailCreate,
            CreatedBy = "api"
        };

        if (r.Files != null)
        {
            int idx = 1;
            foreach (var f in r.Files.Where(x => !string.IsNullOrWhiteSpace(x.ContractFileName)))
                contract.Files.Add(new ContractFile
                {
                    Idx = idx++,
                    ContractFileName = f.ContractFileName.Trim(),
                    ContractFilePath = f.ContractFilePath,
                    ContractFileDesc = f.ContractFileDesc,
                    FlagPublic = f.FlagPublic
                });
        }

        if (r.Elements != null)
        {
            int idx = 1;
            foreach (var el in r.Elements)
                contract.Elements.Add(new ContractElement
                {
                    ElementId = $"EL-API-{idx++}",
                    PartyCode = el.PartyCode,
                    ElementType = string.IsNullOrWhiteSpace(el.ElementType) ? "DIGITAL" : el.ElementType,
                    ElementCode = el.ElementCode,
                    ElementName = el.ElementName,
                    PageIdx = el.PageIdx <= 0 ? 1 : el.PageIdx,
                    ElementX = el.ElementX,
                    ElementY = el.ElementY
                });
        }

        var id = await svc.CreateAsync(contract, parties);
        var created = await svc.GetAsync(id);
        return Ok(new { id, code = created!.Code, contractNo = created.ContractNo, contract = ToDetailDto(created) });
    }

    // ── Màn 1 API: cập nhật InfoDetail & Remark ──────────────────────
    [HttpPut("contracts/{id:int}/info")]
    public async Task<IActionResult> UpdateInfo(int id, [FromBody] ContractInfoUpdateInput input)
    {
        var (ok, msg) = await svc.UpdateInfoDetailAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        var updated = await svc.GetAsync(id);
        return Ok(new { ok, msg, contract = updated != null ? ToDetailDto(updated) : null });
    }

    [HttpPatch("contracts/{id:int}/remark")]
    public async Task<IActionResult> UpdateRemark(int id, [FromBody] RemarkReq r)
    {
        var (ok, msg) = await svc.UpdateRemarkAsync(id, r.Remark);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ── Màn 3 API: CreateMulti ───────────────────────────────────────
    [HttpPost("contracts/create-multi")]
    public async Task<IActionResult> CreateMulti([FromBody] CreateMultiInput input)
    {
        input.CreatedBy = "api";
        var res = await svc.CreateMultiAsync(input);
        if (!res.Ok) return BadRequest(new { ok = false, error = res.Message, batchGuid = res.BatchGuid });
        var list = new List<object>();
        foreach (var id in res.CreatedIds)
        {
            var c = await svc.GetAsync(id);
            if (c != null) list.Add(ToDetailDto(c));
        }
        return Ok(new { ok = true, message = res.Message, batchGuid = res.BatchGuid, createdCount = res.CreatedIds.Count, createdIds = res.CreatedIds, createdNumbers = res.CreatedNumbers, contracts = list });
    }

    // ── Màn 2 API: SignMulti ─────────────────────────────────────────
    [HttpPost("contracts/sign-multi")]
    public async Task<IActionResult> SignMulti([FromBody] SignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
            return BadRequest(new { ok = false, error = "Cần danh sách contractIds để ký nhiều." });
        var res = await svc.SignMultiAsync(input);
        return Ok(res);
    }

    // ── Màn 4 API: Contract_Contract_Info_Sign ───────────────────────
    [HttpPost("contracts/{id:int}/sign-info")]
    public async Task<IActionResult> SignInfo(int id, [FromBody] SignInfoInput input)
    {
        var (ok, msg) = await svc.SignInfoAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        var updated = await svc.GetAsync(id);
        return Ok(new { ok, msg, contract = updated != null ? ToDetailDto(updated) : null });
    }

    [HttpPost("contracts/{id:int}/send")]
    public async Task<IActionResult> Send(int id)
    {
        try { await svc.SendAsync(id); return Ok(new { ok = true }); }
        catch (Exception e) { return BadRequest(new { ok = false, error = e.Message }); }
    }

    [HttpPost("contracts/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        try { await svc.CancelAsync(id); return Ok(new { ok = true }); }
        catch (Exception e) { return BadRequest(new { ok = false, error = e.Message }); }
    }

    [HttpPost("contracts/{id:int}/parties/{pid:int}/sign-cks")]
    public async Task<IActionResult> SignCks(int id, int pid)
    {
        var (ok, msg) = await svc.SignCksAsync(id, pid);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // Cấp mã OTP cho 1 bên (demo trả thẳng mã; thực tế gửi SMS/email).
    [HttpPost("contracts/{id:int}/parties/{pid:int}/otp")]
    public IActionResult Otp(int id, int pid) => Ok(new { code = svc.OtpGenerate(pid) });

    [HttpPost("contracts/{id:int}/parties/{pid:int}/sign-otp")]
    public async Task<IActionResult> SignOtp(int id, int pid, [FromBody] OtpReq r)
    {
        var (ok, msg) = await svc.SignOtpAsync(id, pid, r.Code ?? "");
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    private static object ToListDto(Contract c) => new
    {
        c.Id, c.Code, c.ContractNo, c.ContractRefNo, c.TContractCode, c.TContracName,
        c.Title, type = c.Type?.Name, c.Value, c.CurrencyCode, c.CurrencyRate, c.ValExchange, c.ValPaymented, c.ValRemain,
        status = (int)c.Status, statusCode = Ui.QContractStatusCode(c.Status), statusText = Ui.Status(c.Status).text, statusCss = Ui.Status(c.Status).css,
        effStatus = (int)c.EffStatus, effStatusText = Ui.Eff(c.EffStatus).text,
        c.FlagContractAnnex, c.FlagCheckOrderSign, c.FlagSysGenAccessKey, c.ChannelTypeContract, c.ChannelTypeOTP, c.SignType, c.BatchGuid,
        parties = c.Parties.Count, signed = c.SignedCount, c.CreatedAt, c.ContractDate, c.SentAt, c.CompletedAt
    };

    private static object ToDetailDto(Contract c) => new
    {
        c.Id, c.Code, c.ContractNo, c.ContractRefNo, c.TContractCode, c.TContracName,
        c.Title, c.TypeId, type = c.Type?.Name, c.Body, c.Value, c.Note,
        c.CurrencyCode, c.CurrencyName, c.CurrencyRate, c.ValExchange, c.ValPaymented, c.ValRemain,
        status = (int)c.Status, statusCode = Ui.QContractStatusCode(c.Status), statusText = Ui.Status(c.Status).text, statusCss = Ui.Status(c.Status).css,
        effStatus = (int)c.EffStatus, effStatusText = Ui.Eff(c.EffStatus).text,
        c.ContractDate, c.EffDateStart, c.EffDateEnd, c.CreatedAt, c.SentAt, c.ApprAt, c.ApprBy, c.CompletedAt, c.ConfirmBy, c.CancelAt, c.FinishedAt,
        c.ContractFileName, c.ContractFilePath, c.ContractFileVersion, c.FilePathActual,
        c.FlagContractAnnex, c.FlagOrgCreate, c.FlagCreatePartnerSignFirst, c.FlagCheckOrderSign,
        c.FlagSysGenAccessKey, c.FlagCheckOTP, c.FlagElement, c.FlagSendUserAll, c.FlagActive,
        c.ChannelTypeContract, c.ChannelTypeOTP,
        c.ContractFinishReasonCode, c.ContractFinishReasonName, c.FinishDescription,
        c.ContractFinishReasonFilePath, c.ContractFinishReasonFilePathVersion, c.FinishFileDesc,
        c.NNTFullName, c.ContactName, c.UserNameCreate, c.PositionCreate, c.PhoneNoCreate, c.EMailCreate,
        c.SignType, c.SolutionCodeSignature, c.BatchGuid, c.ContractNoGenMode, c.TypefixCode, c.TypefixInput, c.SeqNumberLength,
        parties = c.Parties.OrderBy(p => p.SignOrder).Select(p => new
        {
            p.Id, p.PartyCode, p.CustomerCodeSys, p.CustomerCode, p.CustomerName,
            p.Name, p.TaxCode, p.Email, p.Phone, p.CustomerAddress, p.CustomerWebsite, p.CustomerMobilePhone, p.ZaloUserID,
            p.BankCode, p.BankName, p.BankAccountNo, p.RepresentName, p.RepresentPosition,
            p.ValContract, p.ValPaymented, p.ValRemain, p.ValExchange,
            p.Description, p.Remark, p.FlagOrgCreate, p.ContractPartyStatus, p.UserToken, p.AccessKey, p.UserSignStatus,
            role = Ui.Role(p.Role), p.SignOrder, p.HasSigned, p.SignedAt
        }),
        signatures = c.Signatures.Select(s => new
        {
            s.Id, s.PartyId, s.SignerName, method = Ui.Method(s.Method), s.CertSubject, s.SignedAt,
            s.ElementType, s.PageIdx, s.SigningReason, s.SerialNumberCA, s.CertIssuer, s.CertTaxCode,
            s.CertNotBefore, s.CertNotAfter, s.SignType, s.SignFrom, s.BatchGuid
        }),
        files = c.Files.OrderBy(f => f.Idx).Select(f => new
        {
            f.Id, f.Idx, f.ContractFileName, f.ContractFilePath, f.ContractFileDesc, f.RefDocType, f.FlagPublic, f.FlagActive
        }),
        elements = c.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id).Select(e => new
        {
            e.Id, e.PartyId, e.ElementId, e.PartyCode, e.ElementType, e.ElementCode, e.ElementName, e.ElementDes,
            e.PageIdx, e.ElementX, e.ElementY, e.ElementWidth, e.ElementHeight, e.ElementTypeValue,
            e.ElementSignStatus, e.TimeOfSigning, e.ConfirmBy, e.SignTypeCTS, e.SerialNumberCA, e.SigningReason
        })
    };
}

public record DashDto(int Total, int Draft, int AwaitingSign, int Completed, decimal TotalValue, List<ByStatusDto> ByStatus);
public record ByStatusDto(string Status, int Count);

public class PartyReq
{
    public string Name { get; set; } = "";
    public string? CustomerName { get; set; }
    public string? PartyCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? TaxCode { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerWebsite { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? ZaloUserID { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public decimal ValContract { get; set; }
    public decimal ValPaymented { get; set; }
    public string? Description { get; set; }
    public string? Remark { get; set; }
    public int Role { get; set; }
}

public class ContractReq
{
    public string? ContractNo { get; set; }
    public string? ContractRefNo { get; set; }
    public string? TContractCode { get; set; }
    public string? TContracName { get; set; }
    public string Title { get; set; } = "";
    public int? TypeId { get; set; }
    public string? Body { get; set; }
    public decimal Value { get; set; }
    public decimal ValPaymented { get; set; }
    public string? CurrencyCode { get; set; }
    public string? CurrencyName { get; set; }
    public decimal CurrencyRate { get; set; } = 1m;
    public DateTime? ContractDate { get; set; }
    public DateTime? EffDateStart { get; set; }
    public DateTime? EffDateEnd { get; set; }
    public string? Note { get; set; }
    public string? ContractFileName { get; set; }
    public string? ContractFilePath { get; set; }
    public string? ContractFileVersion { get; set; }
    public bool FlagContractAnnex { get; set; }
    public bool? FlagOrgCreate { get; set; }
    public bool FlagCreatePartnerSignFirst { get; set; }
    public bool FlagCheckOrderSign { get; set; }
    public bool FlagSysGenAccessKey { get; set; }
    public bool FlagCheckOTP { get; set; }
    public string? ChannelTypeContract { get; set; }
    public string? ChannelTypeOTP { get; set; }
    public string? SignType { get; set; }
    public string? SolutionCodeSignature { get; set; }
    public string? NNTFullName { get; set; }
    public string? ContactName { get; set; }
    public string? UserNameCreate { get; set; }
    public string? PositionCreate { get; set; }
    public string? PhoneNoCreate { get; set; }
    public string? EMailCreate { get; set; }
    public List<PartyReq>? Parties { get; set; }
    public List<CreateMultiFileInput>? Files { get; set; }
    public List<CreateMultiElementInput>? Elements { get; set; }
}

public class OtpReq { public string? Code { get; set; } }
public class RemarkReq { public string? Remark { get; set; } }
