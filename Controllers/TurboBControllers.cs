using System.Text;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// 1-3. Mst_Channel (BindDataMst_ChannelEmail, BindDataMst_ChannelSMS, BindDataMst_ChannelZalo)
// ═══════════════════════════════════════════════════════════════════════
public class MstChannelController(ITurboBService svc) : Controller
{
    [HttpGet("/Mst_Channel")]
    [HttpGet("/Mst_Channel/Index")]
    public async Task<IActionResult> Index()
        => View(await svc.GetChannelBundleAsync());

    [HttpGet("/Mst_Channel/BindDataMst_ChannelEmail")]
    public async Task<IActionResult> BindDataMst_ChannelEmail()
    {
        ViewBag.Standalone = true;
        return View("BindDataMst_ChannelEmail", await svc.GetChannelBundleAsync());
    }

    [HttpGet("/Mst_Channel/BindDataMst_ChannelSMS")]
    public async Task<IActionResult> BindDataMst_ChannelSMS()
    {
        ViewBag.Standalone = true;
        return View("BindDataMst_ChannelSMS", await svc.GetChannelBundleAsync());
    }

    [HttpGet("/Mst_Channel/BindDataMst_ChannelZalo")]
    public async Task<IActionResult> BindDataMst_ChannelZalo()
    {
        ViewBag.Standalone = true;
        return View("BindDataMst_ChannelZalo", await svc.GetChannelBundleAsync());
    }

    [HttpPost("/Mst_Channel/Save"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ChannelSaveInput input, string? scope = null)
    {
        input.Actor = "web";
        var normScope = (scope ?? "").Trim().ToUpperInvariant();
        var (ok, msg, _) = await svc.SaveChannelsAsync(input, partial: !string.IsNullOrEmpty(normScope), validateSelectedForms: true, scope: normScope);
        TempData[ok ? "Success" : "Error"] = msg;
        return normScope switch
        {
            "EMAIL" => RedirectToAction(nameof(BindDataMst_ChannelEmail)),
            "SMS" => RedirectToAction(nameof(BindDataMst_ChannelSMS)),
            "ZALO" => RedirectToAction(nameof(BindDataMst_ChannelZalo)),
            _ => RedirectToAction(nameof(Index))
        };
    }

    [HttpPost("/Mst_Channel/ZaloConnect"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ZaloConnect(ZaloConnectInput input)
    {
        input.Actor = "web";
        var (_, msg, _) = await svc.ConnectZaloOaAsync(input);
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Channel/ZaloDisconnect"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ZaloDisconnect()
    {
        var (_, msg) = await svc.DisconnectZaloOaAsync("web");
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 4. Mst_ColumnConfigGroup (BindDataMst_ColumnConfigGroup)
// ═══════════════════════════════════════════════════════════════════════
public class MstColumnConfigGroupController(ITurboBService svc) : Controller
{
    [HttpGet("/Mst_ColumnConfigGroup")]
    [HttpGet("/Mst_ColumnConfigGroup/Index")]
    [HttpGet("/Mst_ColumnConfigGroup/BindDataMst_ColumnConfigGroup")]
    public async Task<IActionResult> Index(string? keyword, int page = 0, int recordcount = 10)
    {
        ViewBag.Keyword = keyword ?? "";
        return View("BindDataMst_ColumnConfigGroup", await svc.SearchColumnConfigGroupsAsync(keyword, page, recordcount));
    }

    [HttpGet("/Mst_ColumnConfigGroup/Create")]
    public IActionResult Create() => View("Create", new ColumnConfigGroup { FlagActive = true });

    [HttpPost("/Mst_ColumnConfigGroup/Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ColumnConfigGroupInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateColumnConfigGroupAsync(input);
        if (!ok)
        {
            TempData["Error"] = msg;
            return View("Create", new ColumnConfigGroup
            {
                ColumnConfigGrpCode = input.ColumnConfigGrpCode,
                ColumnGrpName = input.ColumnGrpName,
                ColumnGrpFormat = input.ColumnGrpFormat,
                ColumnGrpDesc = input.ColumnGrpDesc,
                FlagActive = input.FlagActive
            });
        }
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Mst_ColumnConfigGroup/Update")]
    public async Task<IActionResult> Update(string columnConfigGrpCode)
    {
        var row = await svc.GetColumnConfigGroupAsync(columnConfigGrpCode);
        if (row == null) return NotFound();
        return View("Update", row);
    }

    [HttpPost("/Mst_ColumnConfigGroup/Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string columnConfigGrpCode, ColumnConfigGroupPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateColumnConfigGroupAsync(columnConfigGrpCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Mst_ColumnConfigGroup/Detail")]
    public async Task<IActionResult> Detail(string columnConfigGrpCode)
    {
        var row = await svc.GetColumnConfigGroupAsync(columnConfigGrpCode);
        if (row == null) return NotFound();
        return View("Detail", row);
    }

    [HttpPost("/Mst_ColumnConfigGroup/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string columnConfigGrpCode)
    {
        var (ok, msg) = await svc.DeleteColumnConfigGroupAsync(columnConfigGrpCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 5. Mst_FinishedContractReason (BindDataMst_FinishedContractReason)
// ═══════════════════════════════════════════════════════════════════════
public class MstFinishedContractReasonController(ITurboBService svc) : Controller
{
    [HttpGet("/Mst_FinishedContractReason")]
    [HttpGet("/Mst_FinishedContractReason/Index")]
    [HttpGet("/Mst_FinishedContractReason/BindDataMst_FinishedContractReason")]
    public async Task<IActionResult> Index(string? keyword, string? flagActive, int page = 0, int recordcount = 10)
    {
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("BindDataMst_FinishedContractReason", await svc.SearchFinishedReasonsAsync(keyword, flagActive, page, recordcount));
    }

    [HttpPost("/Mst_FinishedContractReason/Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FinishedReasonInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateFinishedReasonAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_FinishedContractReason/Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string contractFinishReasonCode, FinishedReasonPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateFinishedReasonAsync(contractFinishReasonCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_FinishedContractReason/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string reasonCode)
    {
        var (ok, msg) = await svc.DeleteFinishedReasonAsync(reasonCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Mst_FinishedContractReason/Export")]
    public async Task<IActionResult> Export(string? keyword, string? flagActive)
    {
        var data = await svc.SearchFinishedReasonsAsync(keyword, flagActive, 0, 100);
        var sb = new StringBuilder();
        sb.AppendLine("ContractFinishReasonCode,ContractFinishReasonName,FinishType,FinishDescription,FlagActive");
        foreach (var r in data.Items)
            sb.AppendLine($"\"{r.ContractFinishReasonCode}\",\"{r.ContractFinishReasonName.Replace("\"", "\"\"")}\",\"{r.FinishType}\",\"{(r.FinishDescription ?? "").Replace("\"", "\"\"")}\",\"{(r.FlagActive ? "1" : "0")}\"");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
            "text/csv; charset=utf-8", "Mst_FinishedContractReason.csv");
    }

    [HttpGet("/Mst_FinishedContractReason/ExportTemplate")]
    public IActionResult ExportTemplate()
    {
        const string csv = "ContractFinishReasonCode,ContractFinishReasonName,FinishType,FinishDescription,FlagActive\nF99,Lý do mẫu,FINISHED,Mô tả mẫu,1\n";
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(),
            "text/csv; charset=utf-8", "Template_Mst_FinishedContractReason.csv");
    }

    [HttpPost("/Mst_FinishedContractReason/Import"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file CSV cần nhập.";
            return RedirectToAction(nameof(Index));
        }
        using var sr = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
        var (_, msg, _, _) = await svc.ImportFinishedReasonsCsvAsync(await sr.ReadToEndAsync(), "web");
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 6-8. Mst_SubmissionForm (BindDataMst_SubmissionForm, DetailOtherTemplate, DetailZNSTemplate)
// ═══════════════════════════════════════════════════════════════════════
public class MstSubmissionFormController(ITurboBService svc) : Controller
{
    [HttpGet("/Mst_SubmissionForm")]
    [HttpGet("/Mst_SubmissionForm/Index")]
    [HttpGet("/Mst_SubmissionForm/BindDataMst_SubmissionForm")]
    public async Task<IActionResult> Index(
        string? keyword,
        string? checkedChannelType,
        string? checkedBulletinType,
        string? checkedStatusUse,
        int page = 0,
        int recordcount = 10)
    {
        var filter = new SubmissionFormFilter
        {
            Keyword = keyword,
            CheckedChannelType = checkedChannelType,
            CheckedBulletinType = checkedBulletinType,
            CheckedStatusUse = checkedStatusUse,
            Page = page,
            PageSize = recordcount
        };
        ViewBag.Filter = filter;
        return View("BindDataMst_SubmissionForm", await svc.SearchSubmissionFormsAsync(filter));
    }

    [HttpGet("/Mst_SubmissionForm/Create")]
    public async Task<IActionResult> Create()
        => View("Detail", await svc.GetNewSubmissionFormModelAsync());

    [HttpGet("/Mst_SubmissionForm/Detail")]
    public async Task<IActionResult> Detail(string subformcode)
    {
        var dtl = await svc.GetSubmissionFormDetailAsync(subformcode);
        if (dtl == null) return NotFound();
        return View("Detail", dtl);
    }

    [HttpGet("/Mst_SubmissionForm/DetailOtherTemplate")]
    public async Task<IActionResult> DetailOtherTemplate(string? subformcode)
    {
        ViewBag.Standalone = true;
        var dtl = string.IsNullOrWhiteSpace(subformcode)
            ? await svc.GetNewSubmissionFormModelAsync()
            : (await svc.GetSubmissionFormDetailAsync(subformcode)) ?? await svc.GetNewSubmissionFormModelAsync();
        return View("DetailOtherTemplate", dtl);
    }

    [HttpGet("/Mst_SubmissionForm/DetailZNSTemplate")]
    public async Task<IActionResult> DetailZNSTemplate(string? idZNS, string? subformcode)
    {
        ViewBag.Standalone = true;
        var dtl = string.IsNullOrWhiteSpace(subformcode)
            ? await svc.GetNewSubmissionFormModelAsync()
            : (await svc.GetSubmissionFormDetailAsync(subformcode)) ?? await svc.GetNewSubmissionFormModelAsync();
        var znsCode = string.IsNullOrWhiteSpace(idZNS) ? (dtl.Form.IDZNS ?? "ZNS-HD-001") : idZNS;
        dtl.ZnsTemplateDtl = await svc.GetZnsTemplateDtlAsync(znsCode, dtl.Form.SubFormCode);
        return View("DetailZNSTemplate", dtl);
    }

    [HttpPost("/Mst_SubmissionForm/Save"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        SubmissionFormUpsertInput input,
        string? isCreate,
        string[]? paramZnsKeys,
        string[]? paramZnsSourceTypes,
        string[]? paramZnsSysCodes,
        string[]? paramZnsValues)
    {
        input.Actor = "web";
        if (paramZnsKeys is { Length: > 0 })
        {
            input.ZnsParams = [];
            for (int i = 0; i < paramZnsKeys.Length; i++)
            {
                var srcType = paramZnsSourceTypes != null && i < paramZnsSourceTypes.Length ? paramZnsSourceTypes[i]?.Trim().ToUpperInvariant() : "";
                input.ZnsParams.Add(new SubmissionFormZnsItemInput
                {
                    ParamContractCodeZNS = paramZnsKeys[i],
                    SourceDataType = srcType,
                    ParamContractCode = srcType == "SYS" && paramZnsSysCodes != null && i < paramZnsSysCodes.Length ? paramZnsSysCodes[i] : null,
                    ParamValue = srcType == "INPUT" && paramZnsValues != null && i < paramZnsValues.Length ? paramZnsValues[i] : null
                });
            }
        }

        if (isCreate == "1")
        {
            var (ok, msg, data) = await svc.CreateSubmissionFormAsync(input);
            TempData[ok ? "Success" : "Error"] = msg;
            return ok ? RedirectToAction(nameof(Detail), new { subformcode = data!.SubFormCode }) : RedirectToAction(nameof(Create));
        }
        else
        {
            var patch = new SubmissionFormPatchInput
            {
                SubFormName = input.SubFormName,
                ChannelType = input.ChannelType,
                BulletinType = input.BulletinType,
                IDZNS = input.IDZNS ?? "",
                FlagActive = input.FlagActive,
                SubTitle = input.SubTitle,
                Message = input.Message,
                ZnsParams = input.ZnsParams,
                Actor = "web"
            };
            var (ok, msg, _) = await svc.PatchSubmissionFormAsync(input.SubFormCode, patch);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Detail), new { subformcode = input.SubFormCode });
        }
    }

    [HttpPost("/Mst_SubmissionForm/CreateCopy"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCopy(string sourceSubFormCode, string newSubFormCode, string? newSubFormName)
    {
        var (ok, msg, data) = await svc.CopySubmissionFormAsync(sourceSubFormCode, newSubFormCode, newSubFormName, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return ok ? RedirectToAction(nameof(Detail), new { subformcode = data!.SubFormCode }) : RedirectToAction(nameof(Detail), new { subformcode = sourceSubFormCode });
    }

    [HttpPost("/Mst_SubmissionForm/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string subformcode)
    {
        var (ok, msg) = await svc.DeleteSubmissionFormAsync(subformcode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 9. Sys_Access / GetFunction
// ═══════════════════════════════════════════════════════════════════════
public class SysAccessController(ITurboBService svc) : Controller
{
    [HttpGet("/Sys_Access")]
    [HttpGet("/Sys_Access/Index")]
    public async Task<IActionResult> Index(string? keyword, string? selectedMenu)
    {
        var (menus, accesses) = await svc.GetSysAccessIndexAsync(keyword, selectedMenu);
        ViewBag.Keyword = keyword ?? "";
        ViewBag.SelectedMenu = selectedMenu ?? menus.FirstOrDefault()?.ObjectCode ?? "";
        ViewBag.Accesses = accesses;
        return View("Index", menus);
    }

    [HttpGet("/Sys_Access/GetFunction")]
    public async Task<IActionResult> GetFunction(string? objectcode)
    {
        var code = string.IsNullOrWhiteSpace(objectcode) ? "MENU_QL_HOP_DONG" : objectcode;
        return View("GetFunction", await svc.GetMenuFunctionAssignmentAsync(code));
    }

    [HttpPost("/Sys_Access/SaveFuncObjectInMenu"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFuncObjectInMenu(string menuCode, List<string>? funcCodes)
    {
        var (ok, msg, _) = await svc.SaveMenuFunctionsAsync(menuCode, funcCodes ?? [], "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetFunction), new { objectcode = menuCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 10. Sys_Group / GetSysObject
// ═══════════════════════════════════════════════════════════════════════
public class SysGroupController(ITurboBService svc) : Controller
{
    [HttpGet("/Sys_Group")]
    [HttpGet("/Sys_Group/Index")]
    public async Task<IActionResult> Index(string? groupname, int page = 0, int recordcount = 10)
    {
        ViewBag.GroupName = groupname ?? "";
        return View("Index", await svc.SearchSysGroupsAsync(groupname, page, recordcount));
    }

    [HttpGet("/Sys_Group/Create")]
    public IActionResult Create() => View("Create", new SysGroup { FlagActive = true });

    [HttpPost("/Sys_Group/Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysGroupInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateSysGroupAsync(input);
        if (!ok)
        {
            TempData["Error"] = msg;
            return View("Create", new SysGroup { GroupCode = input.GroupCode, GroupName = input.GroupName, MST = input.MST, FlagActive = input.FlagActive });
        }
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Sys_Group/Update")]
    public async Task<IActionResult> Update(string groupcode)
    {
        var grp = await svc.GetSysGroupAsync(groupcode);
        if (grp == null) return NotFound();
        return View("Update", grp);
    }

    [HttpPost("/Sys_Group/Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string groupcode, SysGroupPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateSysGroupAsync(groupcode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Sys_Group/Detail")]
    public async Task<IActionResult> Detail(string groupcode)
    {
        var grp = await svc.GetSysGroupAsync(groupcode);
        if (grp == null) return NotFound();
        return View("Detail", grp);
    }

    [HttpPost("/Sys_Group/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string groupcode)
    {
        var (ok, msg) = await svc.DeleteSysGroupAsync(groupcode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Sys_Group/GetSysObject")]
    public async Task<IActionResult> GetSysObject(string? groupcode)
    {
        var code = string.IsNullOrWhiteSpace(groupcode) ? "GRP_ADMIN" : groupcode;
        return View("GetSysObject", await svc.GetGroupObjectsAssignmentAsync(code));
    }

    [HttpPost("/Sys_Group/SaveObjectInGroup"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveObjectInGroup(string groupCode, List<string>? objectCodes)
    {
        var (ok, msg, _) = await svc.SaveGroupObjectsAsync(groupCode, objectCodes ?? [], "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetSysObject), new { groupcode = groupCode });
    }
}
