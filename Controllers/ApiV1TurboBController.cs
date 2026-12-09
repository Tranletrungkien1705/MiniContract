using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API v1 cho 10 màn Turbo-B Wave 1:
/// - Mst_Channel (Email/SMS/Zalo)
/// - Mst_ColumnConfigGroup
/// - Mst_FinishedContractReason
/// - Mst_SubmissionForm (+ DetailOtherTemplate + DetailZNSTemplate)
/// - Sys_Access / GetFunction &amp; Sys_Group / GetSysObject
/// Đảm bảo trả đủ cột ở GET projection và hỗ trợ partial PUT/PATCH không wipe trường.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBController(ITurboBService svc) : ControllerBase
{
    // ── 1-3: Mst_Channel ────────────────────────────────────────────────

    [HttpGet("channels")]
    public async Task<IActionResult> GetChannels()
    {
        var b = await svc.GetChannelBundleAsync();
        return Ok(ProjectChannelBundle(b));
    }

    [HttpPut("channels")]
    [HttpPatch("channels")]
    public async Task<IActionResult> SaveChannels([FromBody] ChannelSaveInput input, [FromQuery] bool validate = false)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveChannelsAsync(input, partial: true, validateSelectedForms: validate);
        return ok ? Ok(new { ok, msg, data = ProjectChannelBundle(data) }) : BadRequest(new { error = msg });
    }

    [HttpPost("channels/zalo/connect")]
    public async Task<IActionResult> ConnectZalo([FromBody] ZaloConnectInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.ConnectZaloOaAsync(input);
        return Ok(new { ok, msg, zalo = ProjectZalo(data) });
    }

    [HttpPost("channels/zalo/disconnect")]
    public async Task<IActionResult> DisconnectZalo()
    {
        var (ok, msg) = await svc.DisconnectZaloOaAsync("api");
        return Ok(new { ok, msg });
    }

    // ── 4: Mst_ColumnConfigGroup ────────────────────────────────────────

    [HttpGet("column-config-groups")]
    public async Task<IActionResult> ListColumnConfigGroups([FromQuery] string? q, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchColumnConfigGroupsAsync(q, page, pageSize);
        return Ok(new
        {
            res.TotalCount,
            res.Page,
            res.PageSize,
            res.TotalPages,
            items = res.Items.Select(ProjectColGroup)
        });
    }

    [HttpGet("column-config-groups/{code}")]
    public async Task<IActionResult> GetColumnConfigGroup(string code)
    {
        var row = await svc.GetColumnConfigGroupAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy nhóm cấu hình." }) : Ok(ProjectColGroup(row));
    }

    [HttpPost("column-config-groups")]
    public async Task<IActionResult> CreateColumnConfigGroup([FromBody] ColumnConfigGroupInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateColumnConfigGroupAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectColGroup(data!) }) : BadRequest(new { error = msg });
    }

    private IActionResult FailNotFoundOrBadRequest(string msg)
        => msg.StartsWith("Không tìm thấy", StringComparison.OrdinalIgnoreCase)
            ? NotFound(new { error = msg })
            : BadRequest(new { error = msg });

    [HttpPut("column-config-groups/{code}")]
    [HttpPatch("column-config-groups/{code}")]
    public async Task<IActionResult> UpdateColumnConfigGroup(string code, [FromBody] ColumnConfigGroupPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateColumnConfigGroupAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectColGroup(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("column-config-groups/{code}")]
    public async Task<IActionResult> DeleteColumnConfigGroup(string code)
    {
        var (ok, msg) = await svc.DeleteColumnConfigGroupAsync(code);
        return ok ? Ok(new { ok, msg }) : NotFound(new { error = msg });
    }

    // ── 5: Mst_FinishedContractReason ───────────────────────────────────

    [HttpGet("finished-contract-reasons")]
    public async Task<IActionResult> ListFinishedReasons([FromQuery] string? q, [FromQuery] string? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchFinishedReasonsAsync(q, flagActive, page, pageSize);
        return Ok(new
        {
            res.TotalCount,
            res.Page,
            res.PageSize,
            res.TotalPages,
            items = res.Items.Select(ProjectReason)
        });
    }

    [HttpGet("finished-contract-reasons/{code}")]
    public async Task<IActionResult> GetFinishedReason(string code)
    {
        var row = await svc.GetFinishedReasonAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy lý do kết thúc hợp đồng." }) : Ok(ProjectReason(row));
    }

    [HttpPost("finished-contract-reasons")]
    public async Task<IActionResult> CreateFinishedReason([FromBody] FinishedReasonInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateFinishedReasonAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectReason(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("finished-contract-reasons/{code}")]
    [HttpPatch("finished-contract-reasons/{code}")]
    public async Task<IActionResult> UpdateFinishedReason(string code, [FromBody] FinishedReasonPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateFinishedReasonAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectReason(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("finished-contract-reasons/{code}")]
    public async Task<IActionResult> DeleteFinishedReason(string code)
    {
        var (ok, msg) = await svc.DeleteFinishedReasonAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 6-8: Mst_SubmissionForm ─────────────────────────────────────────

    [HttpGet("submission-forms")]
    public async Task<IActionResult> ListSubmissionForms(
        [FromQuery] string? q,
        [FromQuery] string? channelType,
        [FromQuery] string? bulletinType,
        [FromQuery] string? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchSubmissionFormsAsync(new SubmissionFormFilter
        {
            Keyword = q,
            CheckedChannelType = channelType,
            CheckedBulletinType = bulletinType,
            CheckedStatusUse = flagActive,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new
        {
            res.TotalCount,
            res.Page,
            res.PageSize,
            res.TotalPages,
            items = res.Items.Select(ProjectSubmissionFormSummary)
        });
    }

    [HttpGet("submission-forms/params")]
    public async Task<IActionResult> ListSubmissionFormParams()
        => Ok((await svc.GetParamContractSubmissFormsAsync()).Select(p => new
        {
            p.Id, p.ParamContractCode, p.ParamContractName, p.ParamContractType, p.ParamContractDes, p.FlagActive
        }));

    [HttpGet("submission-forms/zns-template/{idZns}")]
    public async Task<IActionResult> GetZnsTemplate(string idZns, [FromQuery] string? subFormCode)
        => Ok(await svc.GetZnsTemplateDtlAsync(idZns, subFormCode));

    [HttpGet("submission-forms/{code}")]
    public async Task<IActionResult> GetSubmissionForm(string code)
    {
        var dtl = await svc.GetSubmissionFormDetailAsync(code);
        return dtl == null ? NotFound(new { error = "Không tìm thấy mẫu nội dung gửi." }) : Ok(ProjectSubmissionFormDetail(dtl));
    }

    [HttpPost("submission-forms")]
    public async Task<IActionResult> CreateSubmissionForm([FromBody] SubmissionFormUpsertInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateSubmissionFormAsync(input);
        if (!ok) return BadRequest(new { error = msg });
        var dtl = await svc.GetSubmissionFormDetailAsync(data!.SubFormCode);
        return Ok(new { ok, msg, data = ProjectSubmissionFormDetail(dtl!) });
    }

    [HttpPut("submission-forms/{code}")]
    [HttpPatch("submission-forms/{code}")]
    public async Task<IActionResult> PatchSubmissionForm(string code, [FromBody] SubmissionFormPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.PatchSubmissionFormAsync(code, input);
        if (!ok) return FailNotFoundOrBadRequest(msg);
        var dtl = await svc.GetSubmissionFormDetailAsync(data!.SubFormCode);
        return Ok(new { ok, msg, data = ProjectSubmissionFormDetail(dtl!) });
    }

    [HttpPost("submission-forms/{code}/copy")]
    public async Task<IActionResult> CopySubmissionForm(string code, [FromBody] CopyFormReq req)
    {
        var (ok, msg, data) = await svc.CopySubmissionFormAsync(code, req.NewSubFormCode ?? "", req.NewSubFormName, "api");
        if (!ok) return FailNotFoundOrBadRequest(msg);
        var dtl = await svc.GetSubmissionFormDetailAsync(data!.SubFormCode);
        return Ok(new { ok, msg, data = ProjectSubmissionFormDetail(dtl!) });
    }

    [HttpDelete("submission-forms/{code}")]
    public async Task<IActionResult> DeleteSubmissionForm(string code)
    {
        var (ok, msg) = await svc.DeleteSubmissionFormAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 9: Sys_Access / GetFunction ─────────────────────────────────────

    [HttpGet("sys-access/menus")]
    public async Task<IActionResult> ListMenus([FromQuery] string? q, [FromQuery] string? selectedMenu)
    {
        var (menus, accesses) = await svc.GetSysAccessIndexAsync(q, selectedMenu);
        return Ok(new
        {
            menus = menus.Select(ProjectSysObject),
            accesses = accesses.Select(ProjectSysAccess)
        });
    }

    [HttpGet("sys-access/menus/{menuCode}/functions")]
    public async Task<IActionResult> GetMenuFunctions(string menuCode)
    {
        var vm = await svc.GetMenuFunctionAssignmentAsync(menuCode);
        return Ok(new
        {
            vm.MenuObjectCode,
            vm.MenuObjectName,
            vm.SelectedFunctionCodes,
            allFunctions = vm.AllFunctions.Select(ProjectSysObject)
        });
    }

    [HttpPut("sys-access/menus/{menuCode}/functions")]
    public async Task<IActionResult> SaveMenuFunctions(string menuCode, [FromBody] SaveCodesReq req)
    {
        var (ok, msg, count) = await svc.SaveMenuFunctionsAsync(menuCode, req.Codes ?? [], "api");
        return ok ? Ok(new { ok, msg, assignedCount = count }) : BadRequest(new { error = msg });
    }

    // ── 10: Sys_Group / GetSysObject ────────────────────────────────────

    [HttpGet("sys-groups")]
    public async Task<IActionResult> ListSysGroups([FromQuery] string? groupName, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchSysGroupsAsync(groupName, page, pageSize);
        return Ok(new
        {
            res.TotalCount,
            res.Page,
            res.PageSize,
            res.TotalPages,
            items = res.Items.Select(ProjectSysGroup)
        });
    }

    [HttpGet("sys-groups/{code}")]
    public async Task<IActionResult> GetSysGroup(string code)
    {
        var grp = await svc.GetSysGroupAsync(code);
        return grp == null ? NotFound(new { error = "Không tìm thấy nhóm người dùng." }) : Ok(ProjectSysGroup(grp));
    }

    [HttpPost("sys-groups")]
    public async Task<IActionResult> CreateSysGroup([FromBody] SysGroupInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateSysGroupAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectSysGroup(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("sys-groups/{code}")]
    [HttpPatch("sys-groups/{code}")]
    public async Task<IActionResult> UpdateSysGroup(string code, [FromBody] SysGroupPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateSysGroupAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectSysGroup(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("sys-groups/{code}")]
    public async Task<IActionResult> DeleteSysGroup(string code)
    {
        var (ok, msg) = await svc.DeleteSysGroupAsync(code);
        return ok ? Ok(new { ok, msg }) : NotFound(new { error = msg });
    }

    [HttpGet("sys-groups/{code}/objects")]
    public async Task<IActionResult> GetGroupObjects(string code)
    {
        var vm = await svc.GetGroupObjectsAssignmentAsync(code);
        return Ok(new
        {
            vm.GroupCode,
            vm.GroupName,
            allObjects = vm.AllObjects.Select(ProjectSysObject),
            assignedAccesses = vm.AssignedAccesses.Select(ProjectSysAccess)
        });
    }

    [HttpPut("sys-groups/{code}/objects")]
    public async Task<IActionResult> SaveGroupObjects(string code, [FromBody] SaveCodesReq req)
    {
        var (ok, msg, count) = await svc.SaveGroupObjectsAsync(code, req.Codes ?? [], "api");
        return ok ? Ok(new { ok, msg, assignedCount = count }) : BadRequest(new { error = msg });
    }

    // ── Projections (đủ cột nguồn) ──────────────────────────────────────

    private static object ProjectChannelBundle(ChannelBundleVm b) => new
    {
        channel = new
        {
            b.Channel.Id, b.Channel.OrgID, b.Channel.NetworkID,
            b.Channel.ChannelTypeContract, b.Channel.ChannelTypeOTP, b.Channel.ChannelTypeAccessKey,
            b.Channel.FlagActive, b.Channel.LogLUDTimeUTC, b.Channel.LogLUBy
        },
        email = new
        {
            b.Email.Id, b.Email.OrgID,
            b.Email.SubFormCodeEmailContract, b.Email.SubFormCodeEmailOTP, b.Email.SubFormCodeEmailAccessKey,
            b.Email.MailFrom, b.Email.APIsSendMail, b.Email.ApiKeySendMail, b.Email.SolutionCodeSendMail,
            b.Email.DisplayNameMailFrom, b.Email.FlagActive, b.Email.LogLUDTimeUTC, b.Email.LogLUBy
        },
        sms = new
        {
            b.Sms.Id, b.Sms.OrgID,
            b.Sms.SubFormCodeContractSMS, b.Sms.SubFormCodeSMSOTP, b.Sms.SubFormCodeSMSAccessKey,
            b.Sms.SMSBrandName, b.Sms.FlagActive, b.Sms.LogLUDTimeUTC, b.Sms.LogLUBy
        },
        zalo = ProjectZalo(b.Zalo)
    };

    private static object ProjectZalo(ChannelZaloConfig z) => new
    {
        z.Id, z.OrgID,
        z.SubFormCodeContractZaloUserId, z.SubFormCodeContractPhone, z.SubFormCodeOTP,
        z.SubFormCodeAccessKeyZaloUserId, z.SubFormCodeAccessKeyPhone,
        z.AppID, z.ZaloOAID, z.RefreshToken, z.AccessToken,
        z.FlagActive, z.LogLUDTimeUTC, z.LogLUBy,
        z.FlagIsCustomApp, z.FlagIsConnect, z.AccessCode, z.AppSecret, z.AccessCodeVerify,
        z.moa_OAID, z.moa_OAName, z.moa_OAAvatar
    };

    private static object ProjectColGroup(ColumnConfigGroup g) => new
    {
        g.Id, g.ColumnConfigGrpCode, g.OrgID, g.NetworkID,
        g.ColumnGrpName, g.ColumnGrpFormat, g.ColumnGrpDesc,
        g.FlagActive, g.LogLUDTimeUTC, g.LogLUBy
    };

    private static object ProjectReason(FinishedContractReason r) => new
    {
        r.Id, r.NetworkID, r.ContractFinishReasonCode, r.ContractFinishReasonName,
        r.FinishType, r.FinishDescription, r.FlagActive, r.LogLUDTimeUTC, r.LogLUBy
    };

    private static object ProjectSubmissionFormSummary(SubmissionForm f) => new
    {
        f.Id, f.SubFormCode, f.SubFormName, f.OrgID,
        f.ChannelType, f.BulletinType, f.IDZNS, f.FlagActive, f.LogLUDTimeUTC, f.LogLUBy
    };

    private static object ProjectSubmissionFormDetail(SubmissionFormDetailVm d) => new
    {
        form = ProjectSubmissionFormSummary(d.Form),
        message = new
        {
            d.Message.Id, d.Message.SubmissionFormId, d.Message.SubFormCode,
            d.Message.SubTitle, d.Message.Message, d.Message.FlagActive,
            d.Message.LogLUDTimeUTC, d.Message.LogLUBy
        },
        znsParams = d.ZnsParams.Select(z => new
        {
            z.Id, z.SubmissionFormId, z.SubFormCode, z.ParamContractCodeZNS,
            z.SourceDataType, z.ParamContractCode, z.ParamValue,
            z.ParamContractName, z.ParamContractType, z.FlagActive,
            z.LogLUDTimeUTC, z.LogLUBy
        }),
        d.ZnsTemplateDtl
    };

    private static object ProjectSysObject(SysObject o) => new
    {
        o.Id, o.ObjectCode, o.ObjectName, o.ServiceCode, o.ObjectType,
        o.FlagExecModal, o.FlagActive, o.LogLUDTimeUTC, o.LogLUBy
    };

    private static object ProjectSysGroup(SysGroup g) => new
    {
        g.Id, g.GroupCode, g.GroupName, g.MST, g.FlagActive, g.LogLUDTimeUTC, g.LogLUBy
    };

    private static object ProjectSysAccess(SysAccess a) => new
    {
        a.Id, a.GroupCode, a.ObjectCode, a.LogLUDTimeUTC, a.LogLUBy,
        a.so_ObjectCode, a.so_ObjectName, a.so_ServiceCode, a.so_ObjectType, a.so_FlagExecModal, a.so_FlagActive
    };
}

public record CopyFormReq(string? NewSubFormCode, string? NewSubFormName);
public record SaveCodesReq(List<string>? Codes);
