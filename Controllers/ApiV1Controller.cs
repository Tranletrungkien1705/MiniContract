using Microsoft.AspNetCore.Authorization;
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
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(
    IContractService svc,
    IContractTypeService contractTypeSvc,
    IProductService productSvc,
    IOrgBranchService orgBranchSvc,
    ICustomerService customerSvc,
    IUserService userSvc,
    ITempContractService tempSvc,
    ICache cache,
    ITenantContext tenant) : ControllerBase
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
        => Ok((await svc.TypesAsync()).Select(t => new { t.Id, t.Name, t.Code, t.Description, t.FlagActive, t.BodyTemplate }));

    [HttpGet("contracts")]
    public async Task<IActionResult> Contracts(
        [FromQuery] ContractStatus? status,
        [FromQuery] string? q,
        [FromQuery] string? contractNo,
        [FromQuery] string? contractCode,
        [FromQuery] string? signBy,
        [FromQuery] int? typeId,
        [FromQuery] string? sendStatus,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] bool needToSign = false,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
    {
        var filter = new ContractSearchFilter
        {
            Status = status,
            Keyword = q,
            ContractNo = contractNo,
            ContractCode = contractCode,
            SignBy = signBy,
            TypeId = typeId,
            SendStatus = sendStatus,
            FromDate = fromDate,
            ToDate = toDate,
            NeedToSign = needToSign,
            Page = page ?? 0,
            PageSize = pageSize ?? 15
        };
        if (page.HasValue || pageSize.HasValue)
        {
            var paged = await svc.SearchContractsPagedAsync(filter);
            return Ok(new { paged.Page, paged.PageSize, paged.TotalCount, paged.TotalPages, items = paged.Items.Select(ToListDto) });
        }
        return Ok((await svc.SearchContractsAsync(filter)).Select(ToListDto));
    }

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

    // ── Màn 1 API: cập nhật InfoDetail & Remark (partial-safe) ───────
    [HttpPut("contracts/{id:int}/info")]
    public async Task<IActionResult> UpdateInfo(int id, [FromBody] ContractInfoPatchInput input)
    {
        var (ok, msg) = await svc.PatchInfoDetailAsync(id, input);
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
        try
        {
            await svc.SendAsync(id);
            var emailSvc = HttpContext?.RequestServices?.GetService<IBrevoEmailService>();
            var delivered = 0;
            var failed = 0;
            var provider = "UNCONFIGURED";
            var deliveryNotes = new List<string>();
            if (emailSvc != null)
            {
                var c = await svc.GetAsync(id);
                if (c != null && (c.ChannelTypeContract ?? "EMAIL").Contains("EMAIL", StringComparison.OrdinalIgnoreCase))
                {
                    var baseUrl = $"{Request.Scheme}://{Request.Host}";
                    foreach (var p in c.Parties.Where(x => !x.HasSigned && !string.IsNullOrWhiteSpace(x.Email ?? x.UserEmail)))
                    {
                        var r = await emailSvc.SendContractSigningInviteAsync(c, p, baseUrl);
                        provider = r.Provider;
                        if (r.Success) delivered++;
                        else
                        {
                            failed++;
                            if (deliveryNotes.Count < 3) deliveryNotes.Add(r.Message);
                        }
                    }
                }
            }
            var msg = delivered > 0
                ? $"Đã chuyển hợp đồng sang trạng thái Gửi ký và gửi thành công {delivered} email qua {provider}."
                : failed > 0
                    ? $"Đã chuyển hợp đồng sang trạng thái Gửi ký, nhưng chưa gửi được email ({deliveryNotes.FirstOrDefault() ?? "chưa cấu hình Brevo"})."
                    : "Đã chuyển hợp đồng sang trạng thái Gửi ký.";
            return Ok(new
            {
                ok = true,
                msg,
                emailDelivery = new { delivered, failed, provider, notes = deliveryNotes }
            });
        }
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

    // Cấp mã OTP cho 1 bên (không trả thẳng mã OTP trong response; gửi qua kênh SMS/Email/Zalo đã cấu hình).
    [HttpPost("contracts/{id:int}/parties/{pid:int}/otp")]
    public IActionResult Otp(int id, int pid)
    {
        _ = svc.OtpGenerate(pid);
        return Ok(new { ok = true, sent = true, expiresInSeconds = 300, msg = "Đã tạo mã OTP xác thực và chuyển tới kênh nhận của bên ký." });
    }

    [HttpPost("contracts/{id:int}/parties/{pid:int}/sign-otp")]
    public async Task<IActionResult> SignOtp(int id, int pid, [FromBody] OtpReq r)
    {
        var (ok, msg) = await svc.SignOtpAsync(id, pid, r.Code ?? "");
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 2 API — CONTRACT MODALS (Modal.cshtml)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("contracts/check-no")]
    public async Task<IActionResult> CheckContractNo([FromQuery] string contractNo, [FromQuery] string? excludeCode)
    {
        var (exists, conflict) = await svc.CheckContractNoExistsAsync(contractNo, excludeCode);
        return Ok(new
        {
            exists,
            conflictId = conflict?.Id,
            conflictCode = conflict?.Code,
            conflictNo = conflict?.ContractNo,
            message = exists ? "Số hợp đồng đã tồn tại!" : "Hợp lệ"
        });
    }

    [HttpGet("contracts/search-ref")]
    public async Task<IActionResult> SearchRef([FromQuery] string? contractNo, [FromQuery] string? contractName, [FromQuery] string? contractCode)
        => Ok((await svc.SearchContractRefNoAsync(contractNo, contractName, contractCode)).Select(ToListDto));

    [HttpGet("contracts/{id:int}/modal-data")]
    public async Task<IActionResult> ModalData(int id)
    {
        var vm = await svc.GetModalDataAsync(id);
        if (vm.Contract == null) return NotFound(new { error = "Không tìm thấy hợp đồng." });
        return Ok(new
        {
            contract = ToDetailDto(vm.Contract),
            attributes = vm.Attributes.Select(a => new { a.Id, a.AttributeContractCode, a.AttributeName, a.DefaultValues, a.FlagActive }),
            finishReasons = vm.FinishReasons.Select(r => new { r.Id, r.ContractFinishReasonCode, r.ContractFinishReasonName, r.FinishType, r.FinishDescription, r.FlagActive }),
            contractTypes = vm.ContractTypes.Select(t => new { t.Id, t.Code, t.Name, t.Description, t.FlagActive, t.BodyTemplate }),
            checkers = vm.Checkers.Select(c => new { c.Id, c.ContractId, c.ContractCode, c.UserCode, c.Idx, c.UserName, c.Email, c.Position, c.FlagChecker, c.FlagCheck, c.FlagSeq, c.Remark, c.CheckDTimeUTC, c.ApprovedDTimeUTC, c.FlagActive }),
            userAccesses = vm.UserAccesses.Select(u => new { u.Id, u.ContractId, u.ContractCode, u.UserCode, u.UserName, u.EMail, u.CreatedAt }),
            sendHists = vm.SendHists.Select(h => new { h.Id, h.ContractId, h.ContractCode, h.PartyCode, h.UserToken, h.UserName, h.DTimeSend, h.ChannelType, h.BulletinType, h.InfoReceive, h.PartyName, h.FlagActive, h.Remark }),
            refContracts = vm.RefContracts.Select(ToListDto),
            customers = vm.Customers
        });
    }

    [HttpPut("contracts/{id:int}/users")]
    public async Task<IActionResult> SaveUsers(int id, [FromBody] List<UserInContractInput> users)
    {
        var (ok, msg, saved) = await svc.SaveUserInContractAsync(id, users);
        if (!ok) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, users = saved.Select(u => new { u.Id, u.ContractId, u.ContractCode, u.UserCode, u.UserName, u.EMail, u.CreatedAt }) });
    }

    [HttpPost("contracts/{id:int}/checkers")]
    public async Task<IActionResult> SaveChecker(int id, [FromBody] CheckerInput input)
    {
        var (ok, msg, data) = await svc.AddOrUpdateCheckerAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, checker = new { data!.Id, data.ContractId, data.ContractCode, data.UserCode, data.Idx, data.UserName, data.Email, data.Position, data.FlagChecker, data.FlagCheck, data.FlagSeq, data.Remark, data.FlagActive } });
    }

    [HttpPost("contracts/{id:int}/checkers/{checkerId:int}/accept")]
    public async Task<IActionResult> AcceptChecker(int id, int checkerId, [FromBody] CheckerAcceptReq? req = null)
    {
        var actor = User?.Identity?.Name ?? "checker";
        var (ok, msg, data) = await svc.AcceptCheckerAsync(id, checkerId, actor, req?.Remark);
        if (!ok) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, checker = new { data!.Id, data.ContractId, data.ContractCode, data.UserCode, data.Idx, data.UserName, data.FlagChecker, data.FlagCheck, data.CheckDTimeUTC, data.ApprovedDTimeUTC, data.Remark } });
    }

    [HttpDelete("contracts/{id:int}/checkers/{checkerId:int}")]
    public async Task<IActionResult> DeleteChecker(int id, int checkerId)
    {
        var (ok, msg) = await svc.RemoveCheckerAsync(id, checkerId);
        return ok ? Ok(new { ok, msg }) : NotFound(new { ok, error = msg });
    }

    [HttpPut("contracts/{id:int}/attributes")]
    public async Task<IActionResult> UpdateAttribute(int id, [FromBody] ContractAttrEditInput input)
    {
        var (ok, msg, el) = await svc.UpdateAttributeElementAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, element = new { el!.Id, el.ElementId, el.ElementType, el.ElementCode, el.ElementName, el.ElementTypeValue, el.PageIdx } });
    }

    [HttpPost("contracts/{id:int}/finish")]
    public async Task<IActionResult> FinishContract(int id, [FromBody] FinishContractInput input)
    {
        var (ok, msg) = await svc.FinishContractAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        var updated = await svc.GetAsync(id);
        return Ok(new { ok, msg, contract = updated != null ? ToDetailDto(updated) : null });
    }

    [HttpGet("contracts/{id:int}/send-hist")]
    public async Task<IActionResult> SendHist(int id)
        => Ok((await svc.GetSendHistAsync(id)).Select(h => new
        {
            h.Id, h.ContractId, h.ContractCode, h.PartyCode, h.UserToken, h.UserName,
            h.DTimeSend, h.ChannelType, h.BulletinType, h.InfoReceive, h.PartyName,
            h.FlagActive, h.Remark, h.RefCode00, h.RefCode01, h.RefCode02, h.RefCode03, h.LUBy, h.UpdatedAt
        }));

    [HttpPost("contracts/{id:int}/resend")]
    public async Task<IActionResult> Resend(int id, [FromBody] List<ResendItemInput> items)
    {
        var (ok, msg, created) = await svc.ResendContractAsync(id, items);
        if (!ok) return BadRequest(new { ok, error = msg });

        var emailSvc = HttpContext?.RequestServices?.GetService<IBrevoEmailService>();
        var delivered = 0;
        var failed = 0;
        var deliveryErrors = new List<string>();
        if (emailSvc != null)
        {
            var c = await svc.GetAsync(id);
            if (c != null)
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                foreach (var h in created.Where(x => string.Equals(x.ChannelType, "EMAIL", StringComparison.OrdinalIgnoreCase)))
                {
                    var p = c.Parties.FirstOrDefault(x => string.Equals(x.UserToken, h.UserToken, StringComparison.OrdinalIgnoreCase))
                            ?? new ContractParty { Name = h.PartyName ?? h.UserName ?? "Đối tác", Email = h.InfoReceive, UserToken = h.UserToken };
                    var r = await emailSvc.SendContractSigningInviteAsync(c, p, baseUrl, h.Remark);
                    if (r.Success) delivered++;
                    else { failed++; if (deliveryErrors.Count < 3) deliveryErrors.Add(r.Message); }
                }
            }
        }

        return Ok(new
        {
            ok,
            msg = delivered > 0 ? $"{msg} (Brevo gửi thực thành công {delivered} email)." : (failed > 0 ? $"{msg} Lưu ý gửi email: {deliveryErrors.FirstOrDefault()}" : msg),
            emailDelivery = new { delivered, failed, errors = deliveryErrors },
            created = created.Select(h => new { h.Id, h.ContractCode, h.PartyCode, h.UserToken, h.ChannelType, h.BulletinType, h.InfoReceive, h.PartyName, h.DTimeSend })
        });
    }

    [HttpPost("contract-types")]
    public async Task<IActionResult> CreateContractType([FromBody] ContractTypeUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await contractTypeSvc.CreateAsync(input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        var dto = ToContractTypeDto(data, 0);
        return Ok(new { ok, msg, id = data.Id, type = dto, contractType = dto });
    }

    [HttpPut("contract-types/{id:int}")]
    [HttpPatch("contract-types/{id:int}")]
    public async Task<IActionResult> UpdateContractType(int id, [FromBody] ContractTypeUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await contractTypeSvc.PatchAsync(id, input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        var cnt = await contractTypeSvc.GetContractCountAsync(id);
        var dto = ToContractTypeDto(data, cnt);
        return Ok(new { ok, msg, type = dto, contractType = dto });
    }

    [HttpGet("customers/directory")]
    public async Task<IActionResult> CustomerDirectory([FromQuery] string? q)
        => Ok(await svc.SearchCustomersAsync(q));

    [HttpPut("contracts/{id:int}/parties/{partyId:int}/zalo")]
    public async Task<IActionResult> UpdatePartyZalo(int id, int partyId, [FromBody] ZaloUpdateReq r)
    {
        var (ok, msg) = await svc.UpdatePartyZaloAsync(id, partyId, r.ZaloUserID ?? "");
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("contracts/{id:int}/copy")]
    public async Task<IActionResult> CopyContract(int id)
    {
        var (ok, msg, newId) = await svc.CopyContractAsync(id);
        return ok ? Ok(new { ok, msg, newId }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("contracts/{id:int}")]
    public async Task<IActionResult> DeleteContract(int id)
    {
        var (ok, msg) = await svc.DeleteContractAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 2 API — PRODUCTS (Mst_Product: ProductInformation, Update, BindData)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("products/lookups")]
    public async Task<IActionResult> ProductLookups()
    {
        var l = await productSvc.GetLookupsAsync();
        return Ok(new
        {
            types = l.Types.Select(x => new { x.Id, x.ProductType, x.ProductTypeName, x.FlagActive }),
            groups = l.Groups.Select(x => new { x.Id, x.ProductGrpCode, x.ProductGrpCodeParent, x.ProductGrpName, x.ProductGrpDesc, x.ProductGrpLevel, x.FlagActive }),
            brands = l.Brands.Select(x => new { x.Id, x.BrandCode, x.BrandName, x.Remark, x.FlagActive }),
            vatRates = l.VatRates.Select(x => new { x.Id, x.VATRateCode, x.VATRate, x.VATDesc, x.FlagActive }),
            attributes = l.Attributes.Select(x => new { x.Id, x.AttributeCode, x.AttributeName, x.FlagActive }),
            dynamicFields = l.DynamicFields.Select(x => new { x.Id, x.Code, x.Title, x.ControlType, x.DataType, x.DefaultValue, x.FlagActive })
        });
    }

    [HttpGet("products")]
    public async Task<IActionResult> Products(
        [FromQuery] string? keyword,
        [FromQuery] string? productGrpCode,
        [FromQuery] string? types,
        [FromQuery] bool? flagActive,
        [FromQuery] string? attrCode,
        [FromQuery] string? attrValue,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 10)
    {
        var filter = new ProductSearchFilter
        {
            Keyword = keyword,
            ProductGrpCode = productGrpCode,
            ProductTypes = string.IsNullOrWhiteSpace(types) ? null : types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            FlagActive = flagActive,
            AttributeFilters = !string.IsNullOrWhiteSpace(attrCode) && !string.IsNullOrWhiteSpace(attrValue) ? new() { [attrCode] = attrValue } : null,
            Page = page,
            PageSize = pageSize
        };
        var res = await productSvc.SearchAsync(filter);
        return Ok(new
        {
            res.Page,
            res.PageSize,
            res.TotalCount,
            res.TotalPages,
            items = res.Items.Select(r => ToProductListDto(r.Product, r.CountPrdBase, r.SubUnitCount))
        });
    }

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Product(int id)
    {
        var vm = await productSvc.GetDetailAsync(id);
        if (vm == null) return NotFound(new { error = "Không tìm thấy hàng hóa." });
        return Ok(ToProductDetailDto(vm));
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] ProductUpsertInput input)
    {
        input.Actor = "api";
        var res = await productSvc.CreateAsync(input);
        if (!res.Ok) return BadRequest(new { ok = false, error = res.Message, requiresSpecialCharConfirm = res.RequiresSpecialCharConfirm });
        var vm = await productSvc.GetDetailAsync(res.ProductId!.Value);
        return Ok(new { ok = true, message = res.Message, id = res.ProductId, productCode = res.ProductCode, product = vm != null ? ToProductDetailDto(vm) : null });
    }

    [HttpPut("products/{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductPatchInput input)
    {
        input.Actor = "api";
        var res = await productSvc.PatchAsync(id, input);
        if (!res.Ok) return BadRequest(new { ok = false, error = res.Message, requiresSpecialCharConfirm = res.RequiresSpecialCharConfirm });
        var vm = await productSvc.GetDetailAsync(id);
        return Ok(new { ok = true, message = res.Message, product = vm != null ? ToProductDetailDto(vm) : null });
    }

    [HttpPost("products/stop")]
    public async Task<IActionResult> StopProducts([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await productSvc.SetActiveProductsAsync(r.Ids ?? [], false);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/active")]
    public async Task<IActionResult> ActiveProducts([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await productSvc.SetActiveProductsAsync(r.Ids ?? [], true);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/delete")]
    public async Task<IActionResult> DeleteProducts([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await productSvc.DeleteProductsAsync(r.Ids ?? []);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("products/units/{unitId:int}")]
    public async Task<IActionResult> DeleteProductUnit(int unitId)
    {
        var (ok, msg) = await productSvc.DeleteUnitAsync(unitId);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/groups")]
    public async Task<IActionResult> CreateProductGroup([FromBody] ProductGroupReq r)
    {
        var (ok, msg, data) = await productSvc.CreateGroupAsync(r.ProductGrpName ?? "", r.ProductGrpCodeParent);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/brands")]
    public async Task<IActionResult> CreateProductBrand([FromBody] NameReq r)
    {
        var (ok, msg, data) = await productSvc.CreateBrandAsync(r.Name ?? "");
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/attributes")]
    public async Task<IActionResult> CreateProductAttribute([FromBody] NameReq r)
    {
        var (ok, msg, data) = await productSvc.CreateAttributeAsync(r.Name ?? "");
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("products/attributes/{code}")]
    public async Task<IActionResult> UpdateProductAttribute(string code, [FromBody] NameReq r)
    {
        var (ok, msg, data) = await productSvc.UpdateAttributeAsync(code, r.Name ?? "");
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("products/dynamic-fields")]
    public async Task<IActionResult> CreateProductDynamicField([FromBody] DynamicFieldReq r)
    {
        var (ok, msg, data) = await productSvc.CreateDynamicFieldAsync(r.Code, r.Title ?? "", r.ControlType, r.DataType);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("products/dynamic-fields/{code}")]
    public async Task<IActionResult> UpdateProductDynamicField(string code, [FromBody] DynamicFieldReq r)
    {
        var (ok, msg, data) = await productSvc.UpdateDynamicFieldAsync(code, r.Title ?? "", r.ControlType, r.DataType);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 3 API — ORG BRANCHES & CKS (Mst_NNT + Mst_OrgSignConfig)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("org-branches")]
    public async Task<IActionResult> OrgBranches(
        [FromQuery] string? mst,
        [FromQuery] string? name,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var res = await orgBranchSvc.SearchAsync(new OrgBranchSearchFilter
        {
            Mst = mst,
            Name = name,
            FlagActive = flagActive,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new { res.Page, res.PageSize, res.TotalCount, res.TotalPages, items = res.Items.Select(ToOrgBranchDto) });
    }

    [HttpGet("org-branches/{id:int}")]
    public async Task<IActionResult> OrgBranch(int id)
    {
        var b = await orgBranchSvc.GetAsync(id);
        return b == null ? NotFound(new { error = "Không tìm thấy chi nhánh." }) : Ok(ToOrgBranchDto(b));
    }

    [HttpPost("org-branches")]
    public async Task<IActionResult> CreateOrgBranch([FromBody] OrgBranchUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await orgBranchSvc.CreateAsync(input);
        return ok && data != null
            ? Ok(new { ok, msg, id = data.Id, branch = ToOrgBranchDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPut("org-branches/{id:int}")]
    public async Task<IActionResult> UpdateOrgBranch(int id, [FromBody] OrgBranchUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await orgBranchSvc.UpdateAsync(id, input);
        return ok && data != null
            ? Ok(new { ok, msg, branch = ToOrgBranchDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPost("org-branches/{id:int}/active")]
    public async Task<IActionResult> SetOrgBranchActive(int id, [FromBody] ActiveToggleReq r)
    {
        var (ok, msg) = await orgBranchSvc.SetActiveAsync(id, r.Active);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("org-branches/{id:int}/sign-configs")]
    public async Task<IActionResult> SaveOrgSignConfig(int id, [FromBody] OrgSignConfigInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await orgBranchSvc.SaveSignConfigAsync(id, input);
        return ok && data != null
            ? Ok(new { ok, msg, signConfig = ToOrgSignConfigDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("org-branches/{id:int}/sign-configs/{configId:int}")]
    public async Task<IActionResult> DeleteOrgSignConfig(int id, int configId)
    {
        var (ok, msg) = await orgBranchSvc.DeleteSignConfigAsync(id, configId);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("org-branches/check-cert")]
    public IActionResult CheckOrgCert([FromBody] CheckCertReq r)
    {
        var res = orgBranchSvc.InspectCert(r.MST ?? "", r.SignType, r.CANumber);
        return res.Ok ? Ok(res) : BadRequest(res);
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 3 API — CUSTOMERS (Mst_Customer)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("customers/lookups")]
    public async Task<IActionResult> CustomerLookups() => Ok(await customerSvc.GetLookupsAsync());

    [HttpGet("customers")]
    public async Task<IActionResult> Customers(
        [FromQuery] string? keyword,
        [FromQuery] string? q,
        [FromQuery] string? customerGrpCode,
        [FromQuery] string? customerType,
        [FromQuery] string? customerSourceCode,
        [FromQuery] string? mobilePhone,
        [FromQuery] string? contactEmail,
        [FromQuery] bool? flagActive,
        [FromQuery] bool flagDealer = false,
        [FromQuery] bool flagSupplier = false,
        [FromQuery] bool flagEndUser = false,
        [FromQuery] bool flagShipper = false,
        [FromQuery] bool flagBank = false,
        [FromQuery] bool flagInsurrance = false,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var res = await customerSvc.SearchAsync(new CustomerSearchFilter
        {
            Keyword = string.IsNullOrWhiteSpace(keyword) ? q : keyword,
            CustomerGrpCode = customerGrpCode,
            CustomerType = customerType,
            CustomerSourceCode = customerSourceCode,
            MobilePhone = mobilePhone,
            ContactEmail = contactEmail,
            FlagActive = flagActive,
            FlagDealer = flagDealer,
            FlagSupplier = flagSupplier,
            FlagEndUser = flagEndUser,
            FlagShipper = flagShipper,
            FlagBank = flagBank,
            FlagInsurrance = flagInsurrance,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new { res.Page, res.PageSize, res.TotalCount, res.TotalPages, items = res.Items.Select(ToCustomerDto) });
    }

    [HttpGet("customers/{id:int}")]
    public async Task<IActionResult> Customer(int id)
    {
        var c = await customerSvc.GetAsync(id);
        return c == null ? NotFound(new { error = "Không tìm thấy khách hàng." }) : Ok(ToCustomerDto(c));
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CustomerUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await customerSvc.CreateAsync(input);
        return ok && data != null
            ? Ok(new { ok, msg, id = data.Id, customer = ToCustomerDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPut("customers/{id:int}")]
    public async Task<IActionResult> UpdateCustomer(int id, [FromBody] CustomerUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await customerSvc.UpdateAsync(id, input);
        return ok && data != null
            ? Ok(new { ok, msg, customer = ToCustomerDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPost("customers/delete")]
    public async Task<IActionResult> DeleteCustomers([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await customerSvc.DeleteAsync(r.Ids ?? []);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("customers/import")]
    public async Task<IActionResult> ImportCustomers([FromBody] List<CustomerUpsertInput> rows)
    {
        var (ok, msg, added, skipped) = await customerSvc.ImportRowsAsync(rows ?? []);
        return ok ? Ok(new { ok, msg, added, skipped }) : BadRequest(new { ok, error = msg, added, skipped });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 3 API — USERS (Sys_User)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("users")]
    public async Task<IActionResult> Users(
        [FromQuery] string? keyword,
        [FromQuery] string? userType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var res = await userSvc.SearchAsync(new UserSearchFilter
        {
            Keyword = keyword,
            UserType = userType,
            FlagActive = flagActive,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new { res.Page, res.PageSize, res.TotalCount, res.TotalPages, items = res.Items.Select(ToUserDto) });
    }

    [HttpGet("users/{id:int}")]
    public async Task<IActionResult> UserById(int id)
    {
        var u = await userSvc.GetAsync(id);
        return u == null ? NotFound(new { error = "Không tìm thấy người dùng." }) : Ok(ToUserDto(u));
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] SysUserUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await userSvc.CreateAsync(input);
        return ok && data != null
            ? Ok(new { ok, msg, id = data.Id, user = ToUserDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPut("users/{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] SysUserUpsertInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await userSvc.UpdateAsync(id, input);
        return ok && data != null
            ? Ok(new { ok, msg, user = ToUserDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPost("users/{id:int}/change-password")]
    public async Task<IActionResult> ChangeUserPassword(int id, [FromBody] ChangePasswordReq r)
    {
        var (ok, msg) = await userSvc.ChangePasswordAsync(id, r.NewPassword ?? "", r.ConfirmPassword ?? "");
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("users/delete")]
    public async Task<IActionResult> DeleteUsers([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await userSvc.DeleteAsync(r.Ids ?? []);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 4 API — CONTRACT TYPES (Mst_ContractType) & FULL CREATE/UPDATE/SIGN
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("contract-types")]
    public async Task<IActionResult> ContractTypes(
        [FromQuery] string? keyword,
        [FromQuery] bool? flagActive,
        [FromQuery] bool? flagGenContractNo,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var res = await contractTypeSvc.SearchAsync(new ContractTypeSearchFilter
        {
            Keyword = keyword,
            FlagActive = flagActive,
            FlagGenContractNo = flagGenContractNo,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new
        {
            res.Page,
            res.PageSize,
            res.TotalCount,
            res.TotalPages,
            items = res.Items.Select(x => ToContractTypeDto(x.Type, x.ContractCount))
        });
    }

    [HttpGet("contract-types/{id:int}")]
    public async Task<IActionResult> ContractTypeById(int id)
    {
        var ct = await contractTypeSvc.GetAsync(id);
        if (ct == null) return NotFound(new { error = "Không tìm thấy loại hợp đồng." });
        var cnt = await contractTypeSvc.GetContractCountAsync(id);
        return Ok(ToContractTypeDto(ct, cnt));
    }

    [HttpDelete("contract-types/{id:int}")]
    public async Task<IActionResult> DeleteContractTypeApi(int id)
    {
        var (ok, msg) = await contractTypeSvc.DeleteAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("contract-types/{id:int}/suggest-no")]
    public async Task<IActionResult> SuggestContractNo(int id)
    {
        var ct = await contractTypeSvc.GetAsync(id);
        if (ct == null) return NotFound(new { error = "Không tìm thấy loại hợp đồng." });
        var no = await contractTypeSvc.SuggestContractNoAsync(id);
        return Ok(new { ok = true, contractNo = no, flagGenContractNo = ct.FlagGenContractNo });
    }

    [HttpPost("contracts/full")]
    public async Task<IActionResult> CreateContractFull([FromBody] ContractUpsertFullInput input)
    {
        input.CreatedBy = "api";
        var (ok, msg, data) = await svc.CreateFullAsync(input);
        return ok && data != null
            ? Ok(new { ok, msg, id = data.Id, code = data.Code, contractNo = data.ContractNo, contract = ToDetailDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPut("contracts/{id:int}/full")]
    public async Task<IActionResult> UpdateContractFull(int id, [FromBody] ContractUpsertFullInput input)
    {
        input.CreatedBy = "api";
        var (ok, msg, data) = await svc.UpdateFullAsync(id, input);
        return ok && data != null
            ? Ok(new { ok, msg, contract = ToDetailDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpGet("contracts/{id:int}/sign-state")]
    public async Task<IActionResult> ContractSignState(int id, [FromQuery] int? partyId)
    {
        var st = await svc.GetSigningViewStateAsync(id, partyId);
        if (st == null) return NotFound(new { error = "Không tìm thấy hợp đồng." });
        return Ok(new
        {
            contractId = st.Contract.Id,
            contractCode = st.Contract.Code,
            contractNo = st.Contract.ContractNo,
            signingStatus = st.SigningStatus,
            waitReason = st.WaitReason,
            targetPartyId = st.TargetParty?.Id,
            targetPartyCode = st.TargetParty?.PartyCode,
            targetPartyName = st.TargetParty?.Name,
            posListSigning = st.PosListSigning.Select(e => new { e.Id, e.ElementId, e.ElementType, e.ElementName, e.PageIdx, e.ElementSignStatus }),
            confirmedElements = st.ConfirmedElements.Select(e => new { e.Id, e.ElementId, e.ElementType, e.ElementName, e.PageIdx, e.ConfirmBy, e.TimeOfSigning, e.SerialNumberCA })
        });
    }

    [HttpPost("contracts/{id:int}/sign")]
    public async Task<IActionResult> SignContract(int id, [FromBody] SignInfoInput input)
    {
        var (ok, msg) = await svc.SignInfoAsync(id, input);
        if (!ok) return BadRequest(new { ok, error = msg });
        var updated = await svc.GetAsync(id);
        return Ok(new { ok, msg, contract = updated != null ? ToDetailDto(updated) : null });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 5 API — MẪU HỢP ĐỒNG (Contract_TempContract) & BOM (Prd_BOM)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("temp-contracts")]
    public async Task<IActionResult> TempContracts(
        [FromQuery] string? contractName,
        [FromQuery] string? contractType,
        [FromQuery] string? orgCode,
        [FromQuery] bool? flagActive,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var res = await tempSvc.SearchAsync(new TempContractSearchFilter
        {
            ContractName = contractName,
            ContractType = contractType,
            OrgCode = orgCode,
            FlagActive = flagActive,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new { res.Page, res.PageSize, res.TotalCount, res.TotalPages, items = res.Items.Select(ToTempContractDto) });
    }

    [HttpGet("temp-contracts/{id:int}")]
    public async Task<IActionResult> TempContractById(int id)
    {
        var t = await tempSvc.GetAsync(id);
        return t == null ? NotFound(new { error = "Không tìm thấy mẫu hợp đồng." }) : Ok(ToTempContractDto(t));
    }

    [HttpPost("temp-contracts")]
    public async Task<IActionResult> CreateTempContract([FromBody] TempContractUpsertInput input, [FromQuery] string act = "save")
    {
        input.Actor = "api";
        var (ok, msg, data) = await tempSvc.SaveAsync(null, input, act);
        return ok && data != null
            ? Ok(new { ok, msg, id = data.Id, tContractCode = data.TContractCode, tempContract = ToTempContractDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPut("temp-contracts/{id:int}")]
    public async Task<IActionResult> UpdateTempContract(int id, [FromBody] TempContractUpsertInput input, [FromQuery] string act = "save")
    {
        input.Actor = "api";
        var (ok, msg, data) = await tempSvc.SaveAsync(id, input, act);
        return ok && data != null
            ? Ok(new { ok, msg, tempContract = ToTempContractDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPost("temp-contracts/{id:int}/use")]
    public async Task<IActionResult> UseTempContract(int id)
    {
        var (ok, msg, contract) = await tempSvc.UseForContractAsync(id, "api");
        return ok && contract != null
            ? Ok(new { ok, msg, contractId = contract.Id, contractCode = contract.Code, contractNo = contract.ContractNo })
            : BadRequest(new { ok, error = msg });
    }

    [HttpPost("temp-contracts/delete")]
    public async Task<IActionResult> DeleteTempContracts([FromBody] IdListReq r)
    {
        var (ok, msg, count) = await tempSvc.DeleteAsync(r.Ids ?? []);
        return ok ? Ok(new { ok, msg, count }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("products/{id:int}/bom")]
    public async Task<IActionResult> GetProductBom(int id)
    {
        var vm = await productSvc.GetBomAsync(id);
        return vm == null ? NotFound(new { error = "Không tìm thấy hàng hóa." }) : Ok(ToProductBomDto(vm));
    }

    [HttpPut("products/{id:int}/bom")]
    public async Task<IActionResult> SaveProductBom(int id, [FromBody] List<ProductBomItemInput> items)
    {
        var (ok, msg, data) = await productSvc.SaveBomAsync(id, items ?? [], "api");
        return ok && data != null
            ? Ok(new { ok, msg, bom = ToProductBomDto(data) })
            : BadRequest(new { ok, error = msg });
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 6 API — 12 MÀN CONTRACT_CONTRACT (Customer Popup, ESign, Pdf, Multi)
    // ═════════════════════════════════════════════════════════════════

    [HttpGet("customers/popup-search")]
    public async Task<IActionResult> CustomerPopupSearch(
        [FromQuery] string? q,
        [FromQuery] string? customerType,
        [FromQuery] string? customerGrpCode,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 10)
    {
        var res = await customerSvc.PopupSearchAsync(new CustomerPopupSearchFilter
        {
            Keyword = q,
            CustomerTypes = customerType,
            CustomerGrpCodes = customerGrpCode,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new { res.Page, res.PageSize, res.TotalCount, res.TotalPages, items = res.Items.Select(ToCustomerDto) });
    }

    [HttpGet("customers/quick-search")]
    public async Task<IActionResult> CustomerQuickSearch(
        [FromQuery] string? mst,
        [FromQuery] string? name,
        [FromQuery] string? phone,
        [FromQuery] string? email)
    {
        var list = await customerSvc.QuickSearchAsync(mst, name, phone, email);
        return Ok(list.Select(ToCustomerDto));
    }

    [HttpGet("contracts/param-elements")]
    public async Task<IActionResult> ParamElements()
        => Ok((await svc.GetParamContractElementsAsync()).Select(p => new
        {
            p.Id, p.ParamContractCode, p.ParamContractName, p.ParamContractType, p.ParamContractDes, p.FlagActive, p.LUBy, p.UpdatedAt
        }));

    [HttpGet("contracts/{id:int}/elements")]
    public async Task<IActionResult> ContractElements(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound(new { error = "Không tìm thấy hợp đồng.", errorCode = "ErrVinaContract.Contract_Contract_Get" });
        return Ok(new
        {
            contractId = c.Id,
            contractCode = c.Code,
            fileUrl = c.ContractFilePath ?? $"/Contract/Pdf/{c.Id}",
            mode = c.Status == ContractStatus.Draft ? "" : "view",
            elements = c.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id).Select(e => new
            {
                e.Id, e.ElementId, e.PartyCode, e.UserCodeSysSign, e.ElementType, e.ParamContractCode, e.DataType,
                e.ElementCode, e.ElementName, e.ElementDes, e.ElementTypeValue, e.PageIdx,
                e.ElementX, e.ElementY, e.ElementWidth, e.ElementHeight, e.PageWidth, e.PageHeight,
                e.FontSize1, e.FontSize2, e.ElementImageSpec, e.ElementImageName, e.ElementImageBGSpec, e.FlagIsFilePath,
                e.ElementSignStatus, e.TimeOfSigning, e.ConfirmBy, e.SignTypeCTS, e.SerialNumberCA, e.SigningReason,
                e.ElementOpSys, e.ElementBrowser, e.SignFrom, e.ElementIP, e.InfoToken, e.ConfirmDTimeUTC, e.ElementJson, e.FlagActive
            })
        });
    }

    [HttpPut("contracts/{id:int}/elements")]
    public async Task<IActionResult> SaveContractElements(int id, [FromBody] ContractElementsSaveReq req)
    {
        var (ok, msg, saved) = await svc.SaveContractElementsAsync(id, req.Elements ?? [], req.ReplaceAll);
        if (!ok) return BadRequest(new { ok, error = msg, errorCode = "ErrVinaContract.Contract_Contract_Save" });
        return Ok(new
        {
            ok,
            msg,
            elements = saved.Select(e => new
            {
                e.Id, e.ElementId, e.PartyCode, e.UserCodeSysSign, e.ElementType, e.ParamContractCode, e.DataType,
                e.ElementCode, e.ElementName, e.ElementDes, e.ElementTypeValue, e.PageIdx,
                e.ElementX, e.ElementY, e.ElementWidth, e.ElementHeight, e.PageWidth, e.PageHeight,
                e.FontSize1, e.FontSize2, e.ElementImageSpec, e.ElementImageName, e.ElementImageBGSpec, e.FlagIsFilePath,
                e.ElementSignStatus, e.FlagActive
            })
        });
    }

    [HttpGet("contracts/{id:int}/send-hist-popup")]
    public async Task<IActionResult> SendHistPopup(int id, [FromQuery] string? bulletinType, [FromQuery] bool canSend = false)
    {
        var (contract, items) = await svc.GetSendHistPopupAsync(id, bulletinType, canSend);
        if (contract == null) return NotFound(new { error = "Không tìm thấy hợp đồng.", errorCode = "ErrVinaContract.Contract_Contract_Get" });
        return Ok(new
        {
            contractId = contract.Id,
            contractCode = contract.Code,
            contractNo = contract.ContractNo,
            contractName = contract.Title,
            canSend = !string.Equals(bulletinType, "OTP", StringComparison.OrdinalIgnoreCase) && canSend,
            items = items.Select(h => new
            {
                h.Id, h.ContractId, h.ContractCode, h.PartyCode, h.PartyName, h.UserName,
                h.UserToken, h.ChannelType, h.BulletinType, h.InfoReceive, h.DTimeSend,
                h.FlagActive, h.Remark, h.RefCode00, h.RefCode01, h.RefCode02, h.RefCode03, h.LUBy, h.UpdatedAt
            })
        });
    }

    [HttpPost("contracts/{id:int}/esign")]
    public async Task<IActionResult> ESign(int id, [FromBody] ESignRequestInput input)
    {
        var (ok, msg, errorCode, data) = await svc.ApprovedAndSignAsync(id, input);
        if (!ok || data == null) return BadRequest(new { ok = false, error = msg, errorCode });
        return Ok(new { ok = true, msg, contract = ToDetailDto(data) });
    }

    [HttpPost("contracts/esign-multi")]
    public async Task<IActionResult> ESignMulti([FromBody] ESignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
            return BadRequest(new { ok = false, error = "Chưa chọn hợp đồng để ký.", errorCode = "ErrVinaContract.Contract_Contract_Approved" });
        return Ok(await svc.ApprovedSignAndSendMessageBatchAsync(input, isRemote: false));
    }

    [HttpPost("contracts/esign-multi-remote")]
    public async Task<IActionResult> ESignMultiRemote([FromBody] ESignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
            return BadRequest(new { ok = false, error = "Chưa chọn hợp đồng để ký từ xa.", errorCode = "ErrVinaContract.Contract_Contract_Approved" });
        return Ok(await svc.ApprovedSignAndSendMessageBatchAsync(input, isRemote: true));
    }

    [HttpPost("contracts/seq-contract-no")]
    public async Task<IActionResult> SeqContractNoGen([FromBody] SeqContractNoGenInput input)
    {
        var res = await svc.GenerateContractNosAsync(input);
        return res.Ok ? Ok(res) : BadRequest(new { ok = false, error = res.Message });
    }

    [HttpPost("contracts/validate-multi")]
    public async Task<IActionResult> ValidateCreateMulti([FromBody] CreateMultiInput input)
        => Ok(await svc.ValidateCreateMultiBatchAsync(input));

    [HttpGet("contracts/change-contract-type")]
    public async Task<IActionResult> ChangeContractType([FromQuery] int? typeId, [FromQuery] string? contractType)
    {
        var vm = await svc.ChangeContractTypeDefaultsAsync(typeId, contractType);
        return vm == null
            ? NotFound(new { error = "Không tìm thấy loại hợp đồng.", errorCode = "ErrVinaContract.Mst_ContractType_CheckDB_OrganNotFound" })
            : Ok(vm);
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 7 API — 12 MÀN CONTRACT_CONTRACT/* + ESIGN/*
    // ═════════════════════════════════════════════════════════════════

    [HttpPut("contracts/{id:int}/parties/{partyId:int}")]
    public async Task<IActionResult> PatchContractParty(int id, int partyId, [FromBody] ContractPartyPatchInput patch)
    {
        var (ok, msg, p) = await svc.PatchContractPartyAsync(id, partyId, patch);
        if (!ok || p == null) return BadRequest(new { ok = false, error = msg });
        return Ok(new
        {
            ok = true,
            msg,
            party = new
            {
                p.Id, p.PartyCode, p.CustomerCodeSys, p.CustomerCode, p.CustomerName,
                p.Name, p.TaxCode, p.Email, p.Phone, p.CustomerAddress, p.CustomerWebsite, p.CustomerMobilePhone, p.ZaloUserID,
                p.BankCode, p.BankName, p.BankAccountNo, p.RepresentName, p.RepresentPosition,
                p.ValContract, p.ValPaymented, p.ValRemain, p.ValExchange,
                p.Description, p.Remark, p.FlagOrgCreate, p.ContractPartyStatus, p.UserToken, p.AccessKey, p.UserSignStatus,
                p.UserCodeSysSign, p.UserCodeSign, p.UserNameSign, p.UserEmail, p.UserPhone, p.UserZalo,
                p.SendDateUTC, p.SendBy, p.FlagSendUser, p.ConfirmBy, p.SignDetailJson, p.FlagCheckPageSign, p.FlagActive,
                p.SignPosition, p.EmailSend, p.SendEmailDTimeUTC, p.SendEmailBy, p.FinishedBy, p.CancelBy, p.InfoToken
            }
        });
    }

    [HttpGet("contracts/party-columns")]
    public async Task<IActionResult> PartyColumns([FromQuery] int? tempContractId)
    {
        var (tpl, cols) = await svc.BuildDynamicPartyColumnsAsync(tempContractId);
        return Ok(new { templateId = tpl?.Id, tContractCode = tpl?.TContractCode, tContracName = tpl?.TContracName, columns = cols });
    }

    [HttpGet("contracts/ref-no")]
    public async Task<IActionResult> RefNoPaged(
        [FromQuery] string? contractNo,
        [FromQuery] string? contractName,
        [FromQuery] string? contractCode,
        [FromQuery] bool onlyProcessing = true,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 10)
    {
        var res = await svc.SearchContractRefNoPagedAsync(contractNo, contractName, contractCode, onlyProcessing, page, pageSize);
        return Ok(new
        {
            res.Page,
            res.PageSize,
            res.TotalCount,
            res.TotalPages,
            res.TotalValContract,
            res.TotalValPaymented,
            items = res.Items.Select(ToListDto)
        });
    }

    [HttpPost("contracts/batch-process")]
    public async Task<IActionResult> BatchProcess([FromBody] CreateMultiInput input, [FromQuery] string actionType = "SAVEDRAFT")
    {
        var (batchGuid, act, results) = await svc.ProcessMultiBatchAsync(input, actionType);
        return Ok(new
        {
            batchGuid,
            actionType = act,
            total = results.Count,
            successCount = results.Count(x => x.Message == "OK"),
            failedCount = results.Count(x => x.Message == "NG"),
            items = results
        });
    }

    [HttpGet("contracts/batch-process/{batchGuid}")]
    public async Task<IActionResult> BatchProcessResult(string batchGuid)
    {
        var results = await svc.GetBatchResultsAsync(batchGuid);
        return Ok(new
        {
            batchGuid,
            total = results.Count,
            successCount = results.Count(x => x.Message == "OK"),
            failedCount = results.Count(x => x.Message == "NG"),
            items = results
        });
    }

    [HttpGet("contracts/batch-process/{batchGuid}/export")]
    public async Task<IActionResult> ExportBatchProcess(string batchGuid)
        => File(await svc.ExportBatchResultsCsvAsync(batchGuid), "text/csv; charset=utf-8", $"BatchResult-{batchGuid}.csv");

    [HttpPost("contracts/send-multi")]
    public async Task<IActionResult> SendMulti([FromBody] SendMultiApiReq req)
    {
        if (req.ContractIds == null || req.ContractIds.Count == 0)
            return BadRequest(new { ok = false, error = "Chưa chọn hợp đồng để gửi.", errorCode = "ErrVinaContract.Contract_Contract_SendContractToParty" });
        var res = await svc.SendMultiContractsAsync(req.ContractIds, req.SendType ?? "NOTRECIEVEDONLY", req.Send2OrgCreate);
        return Ok(res);
    }

    [HttpPost("contracts/{id:int}/esign-server")]
    public async Task<IActionResult> ESignServer(int id, [FromBody] ESignRequestInput input)
    {
        var (ok, msg, errorCode, data) = await svc.ApprovedAndSignServerOrRemoteAsync(id, input, isRemote: false);
        if (!ok || data == null) return BadRequest(new { ok = false, error = msg, errorCode });
        return Ok(new { ok = true, msg, contract = ToDetailDto(data) });
    }

    [HttpPost("contracts/{id:int}/esign-remote")]
    public async Task<IActionResult> ESignRemote(int id, [FromBody] ESignRequestInput input)
    {
        var (ok, msg, errorCode, data) = await svc.ApprovedAndSignServerOrRemoteAsync(id, input, isRemote: true);
        if (!ok || data == null) return BadRequest(new { ok = false, error = msg, errorCode });
        return Ok(new { ok = true, msg, contract = ToDetailDto(data) });
    }

    [HttpPost("esign/party-remote-sign")]
    public async Task<IActionResult> PartyRemoteSign([FromBody] PartyRemoteSignInput input)
    {
        var res = await svc.PartyRemoteSignAsync(input);
        if (!res.Ok) return BadRequest(res);
        return Ok(res);
    }

    private static object ToTempContractDto(TempContract t) => new
    {
        t.Id, t.OrgId, t.TContractCode, t.NetworkID, t.OrgCode, t.ContractType, t.TypeId,
        t.TContracName, t.ContractName, t.TContractBody, t.TContractFileName, t.TContractFilePath,
        t.TContractFileVersion, t.FlagIsFilePath, t.FlagCreatePartnerSignFirst,
        t.FlagCheckOrderSign, t.FlagSysGenAccessKey, t.Remark, t.FlagActive,
        t.CreateBy, t.CreatedAt, t.LUBy, t.UpdatedAt,
        parties = t.Parties.Select(p => new
        {
            p.Id, p.PartyCode, p.CustomerCodeSys, p.CustomerCode, p.CustomerName, p.MST,
            p.CustomerAddress, p.CustomerEmail, p.CustomerPhoneNo, p.CustomerWebsite,
            p.BankAccountNo, p.BankCode, p.BankName, p.RepresentName, p.RepresentPosition,
            p.Description, p.FlagActive
        }),
        users = t.Users.OrderBy(u => u.Idx).Select(u => new
        {
            u.Id, u.PartyCode, u.Idx, u.UserCodeSysSign, u.UserCodeSign, u.UserNameSign,
            u.UserEmail, u.UserPhone, u.UserZalo, u.AccessKey, u.SignDetailJson, u.FlagActive
        }),
        elements = t.Elements.OrderBy(e => e.PageIdx).Select(e => new
        {
            e.Id, e.ElementId, e.SignByCode, e.DataType, e.ElementType, e.ParamContractCode,
            e.ElementCode, e.ElementName, e.ElementDes, e.ElementTypeValue, e.PageIdx,
            e.ElementX, e.ElementY, e.ElementWidth, e.ElementHeight, e.PageWidth, e.PageHeight,
            e.ElementImageName, e.FlagIsFilePath, e.SignTypeCTS, e.FlagActive
        }),
        files = t.Files.OrderBy(f => f.Idx).Select(f => new
        {
            f.Id, f.Idx, f.ContractFileName, f.ContractFilePath, f.ContractFileDesc, f.RefDocType, f.FlagPublic, f.FlagActive
        })
    };

    private static object ToProductBomDto(ProductBomVm vm) => new
    {
        parentProductId = vm.ParentProduct.Id,
        productCodeParent = vm.ParentProduct.ProductCode,
        productCodeUser = vm.ParentProduct.ProductCodeUser,
        productName = vm.ParentProduct.ProductName,
        productType = vm.ParentProduct.ProductType,
        vm.TotalBuyAmount,
        vm.TotalSellAmount,
        items = vm.Items.Select(b => new
        {
            b.Id, b.ParentProductId, b.ProductCodeParent, b.ComponentProductId,
            b.ProductCode, b.ProductCodeUser, b.ProductName, b.UnitCode,
            b.Qty, b.UPBuy, b.UPSell,
            upBuyAmount = b.Qty * b.UPBuy,
            upSellAmount = b.Qty * b.UPSell,
            b.FlagActive
        })
    };

    private static object ToContractTypeDto(ContractType t, int contractCount) => new
    {
        t.Id, t.OrgId, t.NetworkID, t.Code, t.Name, t.Description, t.BodyTemplate, t.FlagActive,
        t.FlagGenContractNo, t.TypefixCode, t.TypefixInput, t.SeqNumberLength,
        t.FlagEmailContract, t.FlagSMSContract, t.FlagZaloContract,
        t.FlagEmailOTP, t.FlagSMSOTP, t.FlagZaloOTP,
        t.FormCodeEmailContract, t.FormCodeSMSContract, t.FormCodeContractUserID, t.FormCodeContractPhone,
        t.FormCodeEmailOTP, t.FormCodeSMSOTP, t.FormCodeZaloOTP,
        t.Remark, t.CreateBy, t.CreatedAt, t.LUBy, t.UpdatedAt,
        contractCount
    };

    private static object ToOrgBranchDto(OrgBranch b) => new
    {
        b.Id, b.OrgId, b.OrgCode, b.NetworkID, b.MST, b.MSTParent, b.NNTFullName, b.NNTShortName,
        b.NNTAddress, b.NNTPhone, b.NNTMobile, b.NNTFax, b.ProvinceCode, b.ProvinceName,
        b.DistrictCode, b.DistrictName, b.AreaCode, b.AreaName, b.DLCode, b.BizType, b.BizFieldCode, b.BizSizeCode,
        b.PresentBy, b.NNTPosition, b.PresentIDNo, b.PresentIDType, b.GovTaxID,
        b.ContactName, b.ContactPhone, b.ContactEmail, b.Website, b.AccNo, b.AccHolder, b.BankName,
        b.SignType, b.CANumber, b.CAOrg, b.CAEffDTimeUTCStart, b.CAEffDTimeUTCEnd,
        b.FlagActive, b.Remark, b.CreatedAt, b.UpdatedAt,
        signConfigs = b.SignConfigs.OrderBy(s => s.Id).Select(ToOrgSignConfigDto)
    };

    private static object ToOrgSignConfigDto(OrgSignConfig s) => new
    {
        s.Id, s.OrgBranchId, s.OrgCode, s.SignType, s.CANumber, s.CAOrg,
        s.CAEffDTimeUTCStart, s.CAEffDTimeUTCEnd, s.CTSPath, s.ServerSignFilePath,
        s.SupplierCode, s.RemoteSignAgreementUUID, s.AuthenCode, s.FlagActive, s.CreatedAt, s.UpdatedAt
    };

    private static object ToCustomerDto(Customer c) => new
    {
        c.Id, c.OrgId, c.NetworkID, c.CustomerCodeSys, c.CustomerCode,
        c.CustomerType, c.CustomerTypeName, c.CustomerGrpCode, c.CustomerGrpName,
        c.CustomerSourceCode, c.CustomerSourceName, c.CustomerSourceNameActual,
        c.CustomerName, c.CustomerNameEN,
        c.CustomerGender, c.CustomerPhoneNo, c.CustomerMobilePhone, c.CustomerAddress,
        c.CustomerEmail, c.CustomerDateOfBirth, c.CustomerAvatarName, c.CustomerAvatarPath,
        c.ProvinceCode, c.ProvinceName,
        c.DistrictCode, c.DistrictName, c.WardCode, c.WardName, c.AreaCode, c.AreaName,
        c.GovIDType, c.GovIDCardNo, c.GovIDCardDate, c.GovIDCardPlace,
        c.ListOfCustDynamicFieldValue, c.GLN,
        c.TaxCode, c.MST, c.BankCode, c.BankName, c.BankAccountNo,
        c.RepresentName, c.RepresentPosition, c.UserCodeOwner,
        c.ContactName, c.ContactPhone, c.ContactEmail, c.Fax, c.Facebook,
        c.InvoiceCustomerName, c.InvoiceCustomerAddress, c.InvoiceOrgName, c.InvoiceEmailSend,
        c.FlagDealer, c.FlagSupplier, c.FlagEndUser, c.FlagShipper, c.FlagBank, c.FlagInsurrance,
        c.FlagActive, c.Remark, c.CreatedAt, c.UpdatedAt
    };

    private static object ToUserDto(SysUser u) => new
    {
        u.Id, u.OrgId, u.NetworkID, u.UserCode, u.UserName,
        u.PhoneNo, u.EMail, u.MST, u.OrganCode, u.DepartmentCode, u.DepartmentName,
        u.Position, u.UserType, u.Avatar, u.ACId, u.UUID, u.FlagDLAdmin, u.FlagSysAdmin, u.FlagNNTAdmin,
        u.FlagViewOrgCreate, u.FlagViewOtherOrgCreate, u.FlagActive,
        u.ACLanguage, u.ACTimeZone, u.Remark, u.CreatedAt, u.UpdatedAt
    };

    private static object ToProductListDto(Product p, int countPrdBase, int subUnitCount) => new
    {
        p.Id, p.OrgId, p.NetworkID, p.ProductCode, p.ProductCodeUser, p.ProductLevelSys, p.ProductDelType,
        p.ProductCodeBase, p.ProductCodeRoot, p.ProductType, p.ProductTypeName, p.ProductGrpCode, p.ProductGrpName,
        p.BrandCode, p.BrandName, p.ProductName, p.ProductBarCode, p.UnitCode, p.ValConvert,
        p.FlagBuy, p.FlagSell, p.UPBuy, p.UPSell, p.VATRateCode, p.VATRate, p.FlagActive,
        p.ProductMnfUrl, p.ProductDrawing, p.ProductUserGuide,
        primaryImageUrl = p.Images.OrderBy(i => i.Idx).Select(i => i.ProductImagePath).FirstOrDefault(),
        images = p.Images.OrderBy(i => i.Idx).Select(i => new { i.Id, i.Idx, i.ProductImagePath, i.ProductImageName, i.ProductImageDesc, i.FlagIsImagePath, i.FlagPrimaryImage, i.FlagActive }),
        files = p.Files.OrderBy(f => f.Idx).Select(f => new { f.Id, f.Idx, f.ProductFileName, f.ProductFilePath, f.ProductFileSpec, f.ProductFileDesc, f.FlagIsFilePath, f.FlagActive }),
        countPrdBase, subUnitCount, p.CreatedAt, p.UpdatedAt
    };

    private static object ToProductDetailDto(ProductDetailVm vm)
    {
        var p = vm.Product;
        return new
        {
            p.Id, p.OrgId, p.NetworkID, p.ProductCode, p.ProductLevelSys, p.ProductCodeUser,
            p.BrandCode, p.BrandName, p.ProductType, p.ProductTypeName, p.ProductGrpCode, p.ProductGrpName,
            p.ProductName, p.ProductNameEN, p.ProductBarCode, p.ProductCodeNetwork, p.ProductCodeBase, p.ProductCodeRoot, p.ProductDelType,
            p.FlagSerial, p.FlagLot, p.FlagFG, p.ValConvert, p.VATRateCode, p.VATRate, p.UnitCode, vm.UnitCodeBase,
            p.FlagSell, p.FlagBuy, p.UPBuy, p.UPSell, p.QtyMaxSt, p.QtyMinSt, p.QtyEffSt,
            p.ListOfPrdDynamicFieldValue, dynamicFields = vm.DynamicFields,
            p.ProductStd, p.ProductExpiry, p.ProductQuyCach, p.ProductMnfUrl, p.ProductIntro,
            p.ProductUserGuide, p.ProductDrawing, p.ProductOrigin,
            p.CustomField1, p.CustomField2, p.CustomField3, p.CustomField4, p.CustomField5,
            p.Remark, p.FlagActive, p.SolutionCode, p.CodeGuid, p.CreateBy, p.CreatedAt, p.LUBy, p.UpdatedAt,
            images = p.Images.OrderBy(i => i.Idx).Select(i => new { i.Id, i.Idx, i.ProductImagePath, i.ProductImageName, i.ProductImageDesc, i.FlagIsImagePath, i.FlagPrimaryImage, i.FlagActive }),
            files = p.Files.OrderBy(f => f.Idx).Select(f => new { f.Id, f.Idx, f.ProductFileName, f.ProductFilePath, f.ProductFileSpec, f.ProductFileDesc, f.FlagIsFilePath, f.FlagActive }),
            attributes = p.Attributes.Select(a => new { a.Id, a.AttributeCode, a.AttributeName, a.AttributeValue, a.FlagActive }),
            subUnits = vm.SubUnits.Select(u => new { u.Id, u.ProductCode, u.ProductCodeUser, u.ProductLevelSys, u.ProductCodeBase, u.ProductCodeRoot, u.UnitCode, u.ValConvert, u.UPBuy, u.UPSell, u.FlagSell, u.FlagBuy, u.FlagActive }),
            sameKind = vm.SameKindProducts.Select(s => new { s.Id, s.ProductCode, s.ProductCodeUser, s.ProductName, s.ProductLevelSys, s.UnitCode, s.ValConvert, s.UPBuy, s.UPSell, s.FlagActive })
        };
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
        c.Id, c.Code, c.NetworkID, c.ContractCodeOS, c.FlagIsOS, c.ContractNo, c.ContractRefNo, c.TContractCode, c.TContracName,
        c.Title, c.TypeId, type = c.Type?.Name, c.Body, c.Value, c.Note,
        c.CurrencyCode, c.CurrencyName, c.CurrencyRate, c.ValExchange, c.ValPaymented, c.ValRemain,
        status = (int)c.Status, statusCode = Ui.QContractStatusCode(c.Status), statusText = Ui.Status(c.Status).text, statusCss = Ui.Status(c.Status).css,
        effStatus = (int)c.EffStatus, effStatusText = Ui.Eff(c.EffStatus).text,
        c.ContractDate, c.EffDateStart, c.EffDateEnd, c.CreatedAt, c.SentAt, c.ApprAt, c.ApprBy, c.CompletedAt, c.ConfirmBy, c.CancelAt, c.FinishedAt,
        c.ContractFileName, c.ContractFilePath, c.ContractFileVersion, c.FilePathActual, c.FlagContractAvailable, c.InfoToken, c.LUBy, c.UpdatedAt,
        c.FlagContractAnnex, c.FlagOrgCreate, c.FlagCreatePartnerSignFirst, c.FlagCheckOrderSign,
        c.FlagSysGenAccessKey, c.FlagCheckOTP, c.FlagElement, c.FlagSendUserAll, c.FlagActive,
        c.ChannelTypeContract, c.ChannelTypeOTP,
        c.ContractFinishReasonCode, c.ContractFinishReasonName, c.FinishDescription,
        c.ContractFinishReasonFilePath, c.ContractFinishReasonFilePathVersion, c.FinishFileDesc,
        c.NNTFullName, c.ContactName, c.UserNameCreate, c.PositionCreate, c.PhoneNoCreate, c.EMailCreate,
        c.SignType, c.SolutionCodeSignature, c.BatchGuid, c.ContractNoGenMode, c.TypefixCode, c.TypefixInput, c.SeqNumberLength,
        c.WorkflowStage, c.SigningMode, c.LegalReviewedBy, c.LegalReviewedAt, c.LegalReviewNote,
        c.AmendedFromContractId, c.AmendmentNo, c.TerminationReason,
        parties = c.Parties.OrderBy(p => p.SignOrder).Select(p => new
        {
            p.Id, p.PartyCode, p.CustomerCodeSys, p.CustomerCode, p.CustomerName,
            p.Name, p.TaxCode, p.Email, p.Phone, p.CustomerAddress, p.CustomerWebsite, p.CustomerMobilePhone, p.ZaloUserID,
            p.BankCode, p.BankName, p.BankAccountNo, p.RepresentName, p.RepresentPosition,
            p.ValContract, p.ValPaymented, p.ValRemain, p.ValExchange,
            p.Description, p.Remark, p.FlagOrgCreate, p.ContractPartyStatus, p.UserToken, p.AccessKey, p.UserSignStatus,
            p.UserCodeSysSign, p.UserCodeSign, p.UserNameSign, p.UserEmail, p.UserPhone, p.UserZalo,
            p.SendDateUTC, p.SendBy, p.FlagSendUser, p.ConfirmBy, p.SignDetailJson, p.FlagCheckPageSign, p.FlagActive,
            p.SignPosition, p.EmailSend, p.SendEmailDTimeUTC, p.SendEmailBy, p.FinishedBy, p.CancelBy, p.InfoToken,
            role = Ui.Role(p.Role), p.SignOrder, p.HasSigned, p.SignedAt
        }),
        signatures = c.Signatures.Select(s => new
        {
            s.Id, s.PartyId, s.SignerName, method = Ui.Method(s.Method), s.CertSubject, s.SignedAt,
            s.ElementType, s.PageIdx, s.SigningReason, s.SerialNumberCA, s.CertIssuer, s.CertTaxCode,
            s.CertNotBefore, s.CertNotAfter, s.SignType, s.SignFrom, s.BatchGuid,
            s.SupplierCode, s.RemoteSignAgreementUUID, s.AuthenCode,
            s.SignatureImageBase64, s.SignMode,
            sha256Hash = ContractExportService.ComputeSignatureFingerprint(c.Id, c.Code, s.PartyId, s.SignerName, s.SignatureValue, s.SignedAt)
        }),
        files = c.Files.OrderBy(f => f.Idx).Select(f => new
        {
            f.Id, f.Idx, f.ContractFileName, f.ContractFilePath, f.ContractFileDesc, f.RefDocType, f.FlagPublic, f.FlagActive
        }),
        elements = c.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id).Select(e => new
        {
            e.Id, e.PartyId, e.ElementId, e.PartyCode, e.UserCodeSysSign, e.ElementType, e.ParamContractCode, e.DataType,
            e.ElementCode, e.ElementName, e.ElementDes, e.PageIdx, e.ElementX, e.ElementY,
            e.ElementWidth, e.ElementHeight, e.PageWidth, e.PageHeight, e.ElementTypeValue,
            e.ElementImageSpec, e.ElementImageName, e.ElementImageBGSpec, e.FlagIsFilePath, e.FontSize1, e.FontSize2,
            e.ElementOpSys, e.ElementBrowser, e.SignFrom, e.ElementIP, e.InfoToken, e.ConfirmDTimeUTC, e.ElementJson, e.FlagActive,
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
public class CheckerAcceptReq { public string? Remark { get; set; } }
public class RemarkReq { public string? Remark { get; set; } }
public class ZaloUpdateReq { public string? ZaloUserID { get; set; } }
public class IdListReq { public List<int>? Ids { get; set; } }
public class NameReq { public string? Name { get; set; } }
public class ProductGroupReq { public string? ProductGrpName { get; set; } public string? ProductGrpCodeParent { get; set; } }
public class DynamicFieldReq { public string? Code { get; set; } public string? Title { get; set; } public int ControlType { get; set; } = 1; public int DataType { get; set; } = 1; }
public class ActiveToggleReq { public bool Active { get; set; } }
public class CheckCertReq { public string? MST { get; set; } public string? SignType { get; set; } public string? CANumber { get; set; } }
public class ChangePasswordReq { public string? NewPassword { get; set; } public string? ConfirmPassword { get; set; } }
public class ContractElementsSaveReq { public bool ReplaceAll { get; set; } = true; public List<ContractElementUpsertInput>? Elements { get; set; } }
public class SendMultiApiReq { public List<int>? ContractIds { get; set; } public string? SendType { get; set; } = "NOTRECIEVEDONLY"; public bool Send2OrgCreate { get; set; } }
