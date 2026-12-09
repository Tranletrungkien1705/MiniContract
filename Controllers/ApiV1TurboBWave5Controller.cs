using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API v1 cho 9 màn Turbo-B Wave 5 (FINAL):
/// - Mst_Product/LoadData
/// - Contract_Contract/LoadContract_ContractParty
/// - Contract_Contract/Modal_Mst_Customer
/// - Contract_Contract/Scripts_Pdf_Multi
/// - Contract_Contract/Template
/// - Idealer (DongAnh, HaiPhong, LamKinh, NinhBinh)
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave5Controller(ITurboBWave5Service svc) : ControllerBase
{
    private IActionResult FailNotFoundOrBadRequest(string msg)
        => msg.Contains("Không tìm thấy", StringComparison.OrdinalIgnoreCase)
           || msg.Contains("NotFound", StringComparison.OrdinalIgnoreCase)
            ? NotFound(new { error = msg })
            : BadRequest(new { error = msg });

    // ── 1. Mst_Product/LoadData ─────────────────────────────────────────
    [HttpGet("mst-products/load-data")]
    public async Task<IActionResult> GetProductLoadData(
        [FromQuery] string? prcode,
        [FromQuery] string? prbscode,
        [FromQuery] string? prlv,
        [FromQuery] string? prroot,
        [FromQuery] string? idx)
    {
        var vm = await svc.GetProductLoadDataAsync(prcode, prbscode, prlv, prroot, idx);
        return Ok(new
        {
            vm.SelectedRootCode,
            vm.Idx,
            rootCount = vm.RootProducts.Count,
            baseItems = vm.BaseItems.Select(ProjectLoadDataItem)
        });
    }

    [HttpPost("mst-products/load-data")]
    public async Task<IActionResult> CreateProductVariant([FromBody] ProductLoadDataUpsertInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertProductVariantAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data = ProjectLoadDataItem(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("mst-products/load-data/{productCode}")]
    [HttpPatch("mst-products/load-data/{productCode}")]
    public async Task<IActionResult> UpdateProductVariant(string productCode, [FromBody] ProductLoadDataUpsertInput input)
    {
        input.ProductCode = productCode;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertProductVariantAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectLoadDataItem(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpGet("mst-products/load-data/unit/{productCode}")]
    public async Task<IActionResult> GetProductUnit(string productCode)
    {
        var (ok, msg, p) = await svc.GetProductUnitByExactCodeAsync(productCode);
        return ok
            ? Ok(new { p!.ProductCode, p.ProductCodeUser, p.ProductName, p.UnitCode, p.ValConvert, p.UPBuy, p.UPSell, p.FlagBuy, p.FlagSell, p.FlagActive })
            : FailNotFoundOrBadRequest(msg);
    }

    // ── 2. Contract_Contract/LoadContract_ContractParty ─────────────────
    [HttpGet("contract-parties")]
    public async Task<IActionResult> GetContractParties(
        [FromQuery] string? contractCode,
        [FromQuery] string? partyCode,
        [FromQuery] string? status,
        [FromQuery] string? keyword)
    {
        var vm = await svc.GetContractPartyPageAsync(contractCode, partyCode, status, keyword);
        return Ok(new
        {
            vm.ContractCode,
            vm.PartyCode,
            items = vm.Items.Select(ProjectContractParty),
            users = vm.Users.Select(u => new
            {
                u.Id, u.ContractCode, u.PartyCode, u.UserCodeSysSign, u.Idx,
                u.UserCodeSign, u.UserNameSign, u.UserEmail, u.UserPhone, u.UserZalo,
                u.UserSignSatus, u.FlagSendUser, u.LogLUDTimeUTC, u.LogLUBy
            })
        });
    }

    [HttpPost("contract-parties")]
    public async Task<IActionResult> CreateContractParty([FromBody] ContractPartyW5Input input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveContractPartyAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data = ProjectContractParty(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("contract-parties/{id:int}")]
    [HttpPatch("contract-parties/{id:int}")]
    public async Task<IActionResult> UpdateContractParty(int id, [FromBody] ContractPartyW5Input input)
    {
        input.Id = id;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveContractPartyAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectContractParty(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("contract-parties/{id:int}")]
    public async Task<IActionResult> DeleteContractParty(int id)
    {
        var (ok, msg) = await svc.DeleteContractPartyAsync(id);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 3. Contract_Contract/Modal_Mst_Customer ─────────────────────────
    [HttpGet("contract-parties/customer-modal")]
    public async Task<IActionResult> GetModalCustomers(
        [FromQuery] string? contractCode,
        [FromQuery] int ctlevel = 2,
        [FromQuery] string? partycode = null,
        [FromQuery] string? customercode = null,
        [FromQuery] string? customertype = null,
        [FromQuery] string? customergrpcode = null,
        [FromQuery] int page = 0,
        [FromQuery] int recordcount = 10)
    {
        var vm = await svc.GetModalCustomerPageAsync(contractCode, ctlevel, partycode, customercode, customertype, customergrpcode, page, recordcount);
        return Ok(new
        {
            vm.ContractCode,
            vm.CtLevel,
            vm.PartyCode,
            vm.Page,
            vm.RecordCount,
            vm.TotalCount,
            customers = vm.Customers.Select(x => new
            {
                x.Customer.CustomerCodeSys,
                x.Customer.CustomerCode,
                x.Customer.CustomerName,
                x.Customer.CustomerType,
                x.Customer.CustomerGrpCode,
                x.Customer.MST,
                x.Customer.CustomerEmail,
                x.Customer.ContactEmail,
                x.Customer.CustomerPhoneNo,
                x.Customer.CustomerMobilePhone,
                x.Customer.ZaloUserID,
                x.Customer.CustomerAddress,
                CustomerWebsite = x.Customer.Facebook,
                x.Customer.BankAccountNo,
                x.Customer.BankName,
                x.Customer.BankCode,
                x.Customer.RepresentName,
                x.Customer.RepresentPosition
            }),
            currentParties = vm.CurrentParties.Select(ProjectContractParty)
        });
    }

    [HttpPost("contract-parties/assign-customer")]
    public async Task<IActionResult> AssignCustomerToParty([FromBody] ModalAssignCustomerInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, assigned) = await svc.AssignCustomersToPartyAsync(input);
        return ok
            ? Ok(new { ok, msg, count = assigned.Count, items = assigned.Select(ProjectContractParty) })
            : FailNotFoundOrBadRequest(msg);
    }

    // ── 4. Contract_Contract/Scripts_Pdf_Multi ──────────────────────────
    [HttpGet("contracts/pdf-multi")]
    public async Task<IActionResult> GetPdfMulti(
        [FromQuery] string? contractCode,
        [FromQuery] string? batchGuid,
        [FromQuery] int currentPdfDataIdx = 0)
    {
        var vm = await svc.GetPdfMultiPageAsync(contractCode, batchGuid, currentPdfDataIdx);
        return Ok(new
        {
            vm.ContractCode,
            vm.BatchGuid,
            vm.CurrentPdfDataIdx,
            vm.FileUrl,
            vm.ContractStatus,
            tbody = vm.TBody == null ? null : new
            {
                vm.TBody.ContractCode,
                vm.TBody.TContractBody,
                vm.TBody.ContractFileSpec,
                vm.TBody.ContractFileName,
                vm.TBody.ContractFilePath,
                vm.TBody.FlagIsFilePath,
                vm.TBody.FlagContractAvailable
            },
            paramElements = vm.ParamElements.Select(p => new
            {
                p.ParamContractCode, p.ParamContractName, p.ParamContractType, p.ParamContractDes, p.FlagActive
            }),
            pdfElements = vm.PdfElements.Select(ProjectPdfElement),
            batchRows = vm.BatchRows.Select(ProjectPdfRow)
        });
    }

    [HttpPost("contracts/pdf-multi/rows")]
    public async Task<IActionResult> CreatePdfMultiRow([FromBody] PdfMultiRowInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertPdfMultiRowAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data = ProjectPdfRow(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("contracts/pdf-multi/rows/{id:int}")]
    [HttpPatch("contracts/pdf-multi/rows/{id:int}")]
    public async Task<IActionResult> UpdatePdfMultiRow(int id, [FromBody] PdfMultiRowInput input)
    {
        input.Id = id;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertPdfMultiRowAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectPdfRow(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("contracts/pdf-multi/elements")]
    public async Task<IActionResult> SavePdfElement([FromBody] PdfElementConfigInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SavePdfElementConfigAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data = ProjectPdfElement(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 5. Contract_Contract/Template ───────────────────────────────────
    [HttpGet("contracts/templates")]
    public async Task<IActionResult> GetTemplates([FromQuery] string? contractCode, [FromQuery] string? elementType)
    {
        var vm = await svc.GetTemplatePageAsync(contractCode, elementType);
        return Ok(new
        {
            signatureTemplates = vm.SignatureTemplates.Select(ProjectSigTemplate),
            paramElements = vm.ParamElements.Select(p => new
            {
                p.Id, p.ParamContractCode, p.ParamContractName, p.ParamContractType, p.ParamContractDes, p.FlagActive, p.LogLUDTimeUTC, p.LogLUBy
            }),
            elementConfigs = vm.ElementConfigs.Select(ProjectPdfElement)
        });
    }

    [HttpPost("contracts/templates/signatures")]
    public async Task<IActionResult> CreateSignatureTemplate([FromBody] SignatureTemplateInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveSignatureTemplateAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data = ProjectSigTemplate(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("contracts/templates/signatures/{templateCode}")]
    [HttpPatch("contracts/templates/signatures/{templateCode}")]
    public async Task<IActionResult> UpdateSignatureTemplate(string templateCode, [FromBody] SignatureTemplateInput input)
    {
        input.TemplateCode = templateCode;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveSignatureTemplateAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectSigTemplate(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("contracts/templates/signatures/{templateCode}")]
    public async Task<IActionResult> DeleteSignatureTemplate(string templateCode)
    {
        var (ok, msg) = await svc.DeleteSignatureTemplateAsync(templateCode);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("contracts/templates/params")]
    public async Task<IActionResult> CreateParamElement([FromBody] ParamContractElementInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveParamContractElementAsync(input, partial: false);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("contracts/templates/params/{paramContractCode}")]
    [HttpPatch("contracts/templates/params/{paramContractCode}")]
    public async Task<IActionResult> UpdateParamElement(string paramContractCode, [FromBody] ParamContractElementInput input)
    {
        input.ParamContractCode = paramContractCode;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveParamContractElementAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 6-9. Idealer Surveys ────────────────────────────────────────────
    [HttpGet("idealer/surveys/{dealerCode}")]
    public async Task<IActionResult> GetIdealerSurvey(string dealerCode, [FromQuery] string? id, [FromQuery] string? contractCode, [FromQuery] string? customerCodeSys)
    {
        var vm = await svc.GetIdealerSurveyPageAsync(dealerCode, id, contractCode, customerCodeSys);
        if (vm.Config.Id == 0)
            return NotFound(new { error = $"Không tìm thấy cấu hình khảo sát '{dealerCode}'." });
        return Ok(new
        {
            config = new
            {
                vm.Config.Id,
                vm.Config.DealerCode,
                vm.Config.ActionName,
                vm.Config.DealerName,
                vm.Config.AppSettingKey,
                vm.Config.SurveyDomainUrl,
                vm.Config.FlagAutoRedirect,
                vm.Config.FlagActive,
                vm.Config.Description,
                vm.Config.LogLUDTimeUTC,
                vm.Config.LogLUBy
            },
            vm.SurveyId,
            vm.ComputedRedirectUrl,
            dispatchLogs = vm.DispatchLogs.Select(ProjectIdealerLog)
        });
    }

    [HttpPut("idealer/surveys/{dealerCode}/config")]
    [HttpPatch("idealer/surveys/{dealerCode}/config")]
    public async Task<IActionResult> UpdateIdealerConfig(string dealerCode, [FromBody] IdealerConfigPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateIdealerConfigAsync(dealerCode, input);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("idealer/surveys/{dealerCode}/dispatch")]
    public async Task<IActionResult> DispatchIdealerSurvey(string dealerCode, [FromBody] IdealerDispatchInput input)
    {
        input.DealerCode = dealerCode;
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.RecordIdealerDispatchAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectIdealerLog(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── Projections ─────────────────────────────────────────────────────
    private static object ProjectLoadDataItem(ProductLoadDataItemVm item) => new
    {
        item.Product.Id,
        item.Product.ProductCode,
        item.Product.ProductCodeUser,
        item.Product.ProductName,
        item.Product.ProductType,
        item.Product.ProductGrpCode,
        item.Product.BrandCode,
        item.Product.ProductLevelSys,
        item.Product.ProductCodeBase,
        item.Product.ProductCodeRoot,
        item.Product.UnitCode,
        item.Product.ValConvert,
        item.Product.QtyEffSt,
        item.Product.UPBuy,
        item.Product.UPSell,
        item.Product.FlagBuy,
        item.Product.FlagSell,
        item.Product.FlagActive,
        item.Product.NetworkID,
        item.Extension.OrgID,
        item.Extension.ClientDelType,
        item.Extension.DTimeUsed,
        item.Extension.LogLUDTimeUTC,
        item.Extension.LogLUBy,
        level2Units = item.Level2Units.Select(l => new
        {
            l.Product.Id,
            l.Product.ProductCode,
            l.Product.ProductCodeUser,
            l.Product.ProductName,
            l.Product.UnitCode,
            l.Product.ValConvert,
            l.Product.UPBuy,
            l.Product.UPSell,
            l.Product.FlagBuy,
            l.Product.FlagSell,
            l.Product.FlagActive,
            l.Extension.ClientDelType
        })
    };

    private static object ProjectContractParty(ContractPartyCombinedVm vm) => new
    {
        vm.Party.Id,
        vm.ContractCode,
        vm.ContractTitle,
        vm.Party.PartyCode,
        vm.Extended.PartyName,
        vm.Party.Role,
        vm.Party.SignOrder,
        vm.Party.CustomerCodeSys,
        vm.Party.CustomerCode,
        vm.Party.CustomerName,
        MST = vm.Party.TaxCode,
        vm.Party.CustomerAddress,
        CustomerEmail = vm.Party.Email,
        CustomerPhoneNo = vm.Party.Phone,
        vm.Party.CustomerMobilePhone,
        vm.Party.CustomerWebsite,
        vm.Party.ZaloUserID,
        vm.Party.BankCode,
        vm.Party.BankName,
        vm.Party.BankAccountNo,
        vm.Party.RepresentName,
        vm.Party.RepresentPosition,
        vm.Party.ValContract,
        vm.Party.ValPaymented,
        vm.Party.ValRemain,
        vm.Party.ValExchange,
        vm.Party.Description,
        vm.Party.Remark,
        vm.Party.FlagOrgCreate,
        vm.Party.ContractPartyStatus,
        vm.Party.UserToken,
        vm.Party.UserSignStatus,
        vm.Extended.OrgID,
        vm.Extended.NetworkID,
        vm.Extended.OrgIDParty,
        vm.Extended.NetworkIDParty,
        vm.Extended.UserCodeSign,
        vm.Extended.UserNameSign,
        vm.Extended.SignDateUTC,
        vm.Extended.SignBy,
        vm.Extended.SignPosition,
        vm.Extended.EmailSend,
        vm.Extended.SendEmailDTimeUTC,
        vm.Extended.SendEmailBy,
        vm.Extended.ContractType,
        vm.Extended.ContractTypeName,
        vm.Extended.ContractFinishReasonCode,
        vm.Extended.ContractFinishReasonName,
        vm.Extended.ContractFinishReasonFilePath,
        vm.Extended.FinishFileDesc,
        vm.Extended.FinishDescription,
        vm.Extended.FinishedDate,
        vm.Extended.FinishedDTimeUTC,
        vm.Extended.FinishedBy,
        vm.Extended.CancelDTimeUTC,
        vm.Extended.CancelBy,
        vm.Extended.ContractFileSpec,
        vm.Extended.ContractFileName,
        vm.Extended.ContractFinishReasonFilePathVersion,
        vm.Extended.ContractFileVersion,
        vm.Extended.ContractFileRef,
        vm.Extended.ContractFileRefName,
        vm.Extended.CTSPath,
        vm.Extended.InfoToken,
        vm.Extended.FlagCreatePartnerSignFirst,
        vm.Extended.FlagCheckPageSign,
        vm.Extended.FlagActive,
        vm.Extended.LogLUDTimeUTC,
        vm.Extended.LogLUBy
    };

    private static object ProjectPdfElement(ContractElementPdfConfig c) => new
    {
        c.Id,
        c.ContractCode,
        c.ElementID,
        c.PartyCode,
        c.UserCodeSysSign,
        c.ElementType,
        c.ParamContractCode,
        c.PageWidth,
        c.PageHeight,
        c.FontSize1,
        c.FontSize2,
        c.SignFrom,
        c.ElementImageSpec,
        c.ElementImageName,
        c.FlagIsFilePath,
        c.ElementOpSys,
        c.ElementBrowser,
        c.ElementIP,
        c.InfoToken,
        c.ElementJson,
        c.FlagActive,
        c.LogLUDTimeUTC,
        c.LogLUBy
    };

    private static object ProjectPdfRow(ContractPdfMultiRow r) => new
    {
        r.Id,
        r.BatchGuid,
        r.ContractCode,
        r.RowIdx,
        r.CustomerCodeSys,
        r.PartyCode,
        r.UserNameSign,
        r.UserEmail,
        r.ParamsJson,
        r.FlagActive,
        r.LogLUDTimeUTC,
        r.LogLUBy
    };

    private static object ProjectSigTemplate(UserSignatureTemplate s) => new
    {
        s.Id,
        s.TemplateCode,
        s.UserCode,
        s.FullName,
        s.Position,
        s.WorkUnit,
        s.Email,
        s.ElementType,
        s.SignatureImageBase64,
        s.SignByText,
        s.ElementName,
        s.FlagDefault,
        s.FlagActive,
        s.LogLUDTimeUTC,
        s.LogLUBy
    };

    private static object ProjectIdealerLog(IdealerSurveyDispatchLog l) => new
    {
        l.Id,
        l.DealerCode,
        l.SurveyId,
        l.ContractCode,
        l.CustomerCodeSys,
        l.CustomerName,
        l.PhoneNo,
        l.Email,
        l.RedirectUrl,
        l.SurveyStatus,
        l.Note,
        l.CreateBy,
        l.CreatedAt,
        l.LogLUDTimeUTC,
        l.LogLUBy
    };
}
