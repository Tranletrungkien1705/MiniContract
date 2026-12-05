using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// 1. Mst_Product/LoadData
// ═══════════════════════════════════════════════════════════════════════
public class MstProductWave5Controller(ITurboBWave5Service svc) : Controller
{
    [HttpGet("/Mst_Product/LoadData")]
    [HttpPost("/Mst_Product/LoadData")]
    public async Task<IActionResult> LoadData(string? prcode, string? prbscode, string? prlv, string? prroot, string? idx)
    {
        var vm = await svc.GetProductLoadDataAsync(prcode, prbscode, prlv, prroot, idx);
        ViewBag.Idx = vm.Idx;
        return View("~/Views/MstProduct/LoadData.cshtml", vm);
    }

    [HttpPost("/Mst_Product/LoadData/SaveVariant"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVariant(ProductLoadDataUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpsertProductVariantAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadData), new { prroot = input.ProductCodeRoot });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 2-5. Contract_Contract (LoadContract_ContractParty, Modal_Mst_Customer, Scripts_Pdf_Multi, Template)
// ═══════════════════════════════════════════════════════════════════════
public class ContractWave5Controller(ITurboBWave5Service svc) : Controller
{
    // ── 2. LoadContract_ContractParty ──────────────────────────────────
    [HttpGet("/Contract_Contract/LoadContract_ContractParty")]
    public async Task<IActionResult> LoadContract_ContractParty(string? contractCode, string? partyCode, string? status, string? keyword)
        => View("~/Views/Contract/LoadContract_ContractParty.cshtml",
            await svc.GetContractPartyPageAsync(contractCode, partyCode, status, keyword));

    [HttpPost("/Contract_Contract/LoadContract_ContractParty"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveContractParty(ContractPartyW5Input input)
    {
        input.Actor = "web";
        var (ok, msg, data) = await svc.SaveContractPartyAsync(input, partial: false, allowUpsert: true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadContract_ContractParty), new { contractCode = data?.ContractCode ?? input.ContractCode });
    }

    [HttpPost("/Contract_Contract/DeleteContractParty"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContractParty(int id, string? contractCode)
    {
        var (ok, msg) = await svc.DeleteContractPartyAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadContract_ContractParty), new { contractCode });
    }

    // ── 3. Modal_Mst_Customer ──────────────────────────────────────────
    [HttpGet("/Contract_Contract/Modal_Mst_Customer")]
    [HttpGet("/Contract_Contract/ShowPopupMst_Customer")]
    public async Task<IActionResult> Modal_Mst_Customer(
        string? contractCode,
        int ctlevel = 2,
        string? partycode = null,
        string? customercode = null,
        string? customertype = null,
        string? customergrpcode = null,
        int page = 0,
        int recordcount = 10)
        => View("~/Views/Contract/Modal_Mst_Customer.cshtml",
            await svc.GetModalCustomerPageAsync(contractCode, ctlevel, partycode, customercode, customertype, customergrpcode, page, recordcount));

    [HttpPost("/Contract_Contract/AssignCustomerParty"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCustomerParty(ModalAssignCustomerInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.AssignCustomersToPartyAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal_Mst_Customer), new { contractCode = input.ContractCode, ctlevel = input.CtLevel, partycode = input.PartyCode });
    }

    // ── 4. Scripts_Pdf_Multi ───────────────────────────────────────────
    [HttpGet("/Contract_Contract/Scripts_Pdf_Multi")]
    public async Task<IActionResult> Scripts_Pdf_Multi(string? contractCode, string? batchGuid, int currentPdfDataIdx = 0)
        => View("~/Views/Contract/Scripts_Pdf_Multi.cshtml",
            await svc.GetPdfMultiPageAsync(contractCode, batchGuid, currentPdfDataIdx));

    [HttpPost("/Contract_Contract/Scripts_Pdf_Multi/SaveRow"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePdfMultiRow(PdfMultiRowInput input)
    {
        input.Actor = "web";
        var (ok, msg, data) = await svc.UpsertPdfMultiRowAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts_Pdf_Multi), new
        {
            contractCode = input.ContractCode,
            batchGuid = data?.BatchGuid ?? input.BatchGuid,
            currentPdfDataIdx = data?.RowIdx ?? 0
        });
    }

    [HttpPost("/Contract_Contract/Scripts_Pdf_Multi/SaveElement"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePdfElement(PdfElementConfigInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SavePdfElementConfigAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts_Pdf_Multi), new { contractCode = input.ContractCode });
    }

    // ── 5. Template ────────────────────────────────────────────────────
    [HttpGet("/Contract_Contract/Template")]
    public async Task<IActionResult> Template(string? contractCode, string? elementType)
        => View("~/Views/Contract/Template.cshtml",
            await svc.GetTemplatePageAsync(contractCode, elementType));

    [HttpPost("/Contract_Contract/Template/SaveSignature"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSignatureTemplate(SignatureTemplateInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SaveSignatureTemplateAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Template));
    }

    [HttpPost("/Contract_Contract/Template/DeleteSignature"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSignatureTemplate(string templateCode)
    {
        var (ok, msg) = await svc.DeleteSignatureTemplateAsync(templateCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Template));
    }

    [HttpPost("/Contract_Contract/Template/SaveParam"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveParamContractElement(ParamContractElementInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SaveParamContractElementAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Template));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 6-9. Idealer (4 Surveys)
// ═══════════════════════════════════════════════════════════════════════
public class IdealerWave5Controller(ITurboBWave5Service svc) : Controller
{
    [HttpGet("/Idealer/IdealerDongAnhSurvey")]
    public async Task<IActionResult> IdealerDongAnhSurvey(string? id, string? contractCode, string? customerCodeSys)
        => View("~/Views/Idealer/IdealerDongAnhSurvey.cshtml",
            await svc.GetIdealerSurveyPageAsync("DONGANH", id, contractCode, customerCodeSys));

    [HttpGet("/Idealer/IdealerHaiPhongSurvey")]
    public async Task<IActionResult> IdealerHaiPhongSurvey(string? id, string? contractCode, string? customerCodeSys)
        => View("~/Views/Idealer/IdealerHaiPhongSurvey.cshtml",
            await svc.GetIdealerSurveyPageAsync("HAIPHONG", id, contractCode, customerCodeSys));

    [HttpGet("/Idealer/IdealerLamKinhSurvey")]
    public async Task<IActionResult> IdealerLamKinhSurvey(string? id, string? contractCode, string? customerCodeSys)
        => View("~/Views/Idealer/IdealerLamKinhSurvey.cshtml",
            await svc.GetIdealerSurveyPageAsync("LAMKINH", id, contractCode, customerCodeSys));

    [HttpGet("/Idealer/IdealerNinhBinhSurvey")]
    public async Task<IActionResult> IdealerNinhBinhSurvey(string? id, string? contractCode, string? customerCodeSys)
        => View("~/Views/Idealer/IdealerNinhBinhSurvey.cshtml",
            await svc.GetIdealerSurveyPageAsync("NINHBINH", id, contractCode, customerCodeSys));

    [HttpPost("/Idealer/SaveConfig"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveConfig(string dealerCode, string actionName, IdealerConfigPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateIdealerConfigAsync(dealerCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(string.IsNullOrWhiteSpace(actionName) ? nameof(IdealerDongAnhSurvey) : actionName);
    }

    [HttpPost("/Idealer/Dispatch"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Dispatch(string actionName, IdealerDispatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.RecordIdealerDispatchAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(string.IsNullOrWhiteSpace(actionName) ? nameof(IdealerDongAnhSurvey) : actionName, new { id = input.SurveyId });
    }
}
