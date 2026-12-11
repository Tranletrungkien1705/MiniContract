using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API v1 cho 12 màn Turbo-B Wave 4:
/// - Home (About, Contact)
/// - Mst_Customer (MainInformation, AdditionalInformation, Modals / DynamicFields / QuickAdd / Customer_Check)
/// - Mst_Product (GetBOM, ProductOtherInformation)
/// - Mst_Channel (Mst_Channel_Info)
/// - EmailContent (GuiDoiTac, GuiOTP, KetThucHD)
/// - ESign (Notification)
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave4Controller(ITurboBWave4Service svc) : ControllerBase
{
    private IActionResult FailNotFoundOrBadRequest(string msg)
        => msg.Contains("Không tìm thấy", StringComparison.OrdinalIgnoreCase)
           || msg.Contains("NotFound", StringComparison.OrdinalIgnoreCase)
            ? NotFound(new { error = msg })
            : BadRequest(new { error = msg });

    // ── 1-2: Home About & Contact ───────────────────────────────────────
    [HttpGet("home/about")]
    public async Task<IActionResult> GetHomeAbout()
        => Ok(await svc.GetHomeAboutAsync());

    [HttpGet("home/contact")]
    public async Task<IActionResult> GetHomeContact()
    {
        var vm = await svc.GetHomeContactAsync();
        return Ok(new
        {
            vm.Message,
            primaryOrg = vm.PrimaryOrg == null ? null : new { vm.PrimaryOrg.OrgCode, vm.PrimaryOrg.MST, vm.PrimaryOrg.NNTFullName, vm.PrimaryOrg.NNTAddress, vm.PrimaryOrg.ContactEmail, vm.PrimaryOrg.ContactPhone },
            inquiries = vm.Inquiries.Select(x => new { x.Id, x.FullName, x.Email, x.Phone, x.Subject, x.Message, x.InquiryStatus, x.CreateBy, x.CreatedAt })
        });
    }

    [HttpPost("home/contact")]
    public async Task<IActionResult> PostHomeContact([FromBody] HomeContactInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateContactInquiryAsync(input);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { error = msg });
    }

    // ── 3-5: Mst_Customer MainInformation, AdditionalInformation, Modals ─
    [HttpGet("mst-customers/wave4")]
    public async Task<IActionResult> GetCustomerWave4([FromQuery] string? customerCodeSys, [FromQuery] string? customerCode)
    {
        var vm = await svc.GetCustomerWave4Async(customerCodeSys, customerCode);
        return Ok(ProjectCustomerWave4(vm));
    }

    [HttpPut("mst-customers/main-information")]
    [HttpPatch("mst-customers/main-information")]
    public async Task<IActionResult> SaveCustomerMainInfo([FromBody] CustomerMainInfoInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, vm) = await svc.SaveCustomerMainInfoAsync(input, partial: true, standalone: true);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerWave4(vm!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("mst-customers/additional-information")]
    [HttpPatch("mst-customers/additional-information")]
    public async Task<IActionResult> SaveCustomerAdditionalInfo([FromBody] CustomerAdditionalInfoInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, vm) = await svc.SaveCustomerAdditionalInfoAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerWave4(vm!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpGet("mst-customers/dynamic-fields")]
    public async Task<IActionResult> GetCustomerDynamicFields()
        => Ok(await svc.ListCustomerDynamicFieldsAsync());

    [HttpPost("mst-customers/dynamic-fields")]
    public async Task<IActionResult> CreateCustomerDynamicField([FromBody] CustomerDynamicFieldInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateCustomerDynamicFieldAsync(input);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { error = msg });
    }

    [HttpPut("mst-customers/dynamic-fields/{code}")]
    public async Task<IActionResult> UpdateCustomerDynamicField(string code, [FromBody] CustomerDynamicFieldInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateCustomerDynamicFieldAsync(code, input);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("mst-customers/check")]
    public async Task<IActionResult> CheckCustomerDuplicate([FromBody] CustomerCheckInput input)
        => Ok(await svc.CheckCustomerDuplicateAsync(input));

    [HttpPost("mst-customers/quick-group")]
    public async Task<IActionResult> QuickAddGroup([FromBody] QuickCustomerGroupInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.QuickAddCustomerGroupAsync(input);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("mst-customers/quick-source")]
    public async Task<IActionResult> QuickAddSource([FromBody] QuickCustomerSourceInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.QuickAddCustomerSourceAsync(input);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("mst-customers/quick-area")]
    public async Task<IActionResult> QuickAddArea([FromBody] QuickAreaInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.QuickAddAreaAsync(input);
        return ok ? Ok(new { ok, msg, data }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 6-7: Mst_Product GetBOM & ProductOtherInformation ───────────────
    [HttpGet("mst-products/bom")]
    public async Task<IActionResult> GetBom([FromQuery] string? productCodeParent, [FromQuery] string? keyword)
    {
        var vm = await svc.GetBomPageAsync(productCodeParent, keyword);
        return Ok(new
        {
            vm.SelectedProductCodeParent,
            vm.TotalBomBuy,
            vm.TotalBomSell,
            items = vm.BomItems.Select(ProjectBom),
            candidates = vm.ComponentCandidates.Select(p => new { p.ProductCode, p.ProductCodeUser, p.ProductName, p.UPBuy, p.UPSell })
        });
    }

    [HttpPost("mst-products/bom")]
    public async Task<IActionResult> UpsertBom([FromBody] PrdBomUpsertInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertBomItemAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectBom(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("mst-products/bom/{productCodeParent}/{productCode}")]
    public async Task<IActionResult> DeleteBom(string productCodeParent, string productCode)
    {
        var (ok, msg) = await svc.DeleteBomItemAsync(productCodeParent, productCode);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpGet("mst-products/other-info/{productCode}")]
    public async Task<IActionResult> GetProductOtherInfo(string productCode)
    {
        var vm = await svc.GetProductOtherInfoAsync(productCode);
        if (vm.Product.Id == 0)
            return NotFound(new { error = $"ErrVinaContract.Mst_Product_CheckDB_ProductNotFound: Không tìm thấy hàng hóa '{productCode}'." });
        return Ok(ProjectProductOtherInfo(vm));
    }

    [HttpPut("mst-products/other-info")]
    [HttpPatch("mst-products/other-info")]
    public async Task<IActionResult> SaveProductOtherInfo([FromBody] ProductOtherInfoInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveProductOtherInfoAsync(input, partial: true);
        if (!ok) return FailNotFoundOrBadRequest(msg);
        var vm = await svc.GetProductOtherInfoAsync(data!.ProductCode);
        return Ok(new { ok, msg, data = ProjectProductOtherInfo(vm) });
    }

    // ── 8: Mst_Channel_Info ─────────────────────────────────────────────
    [HttpGet("mst-channels/info")]
    public async Task<IActionResult> GetChannelInfo()
    {
        var vm = await svc.GetChannelInfoAsync();
        return Ok(ProjectChannelInfo(vm));
    }

    [HttpPut("mst-channels/info")]
    [HttpPatch("mst-channels/info")]
    public async Task<IActionResult> SaveChannelInfo([FromBody] ChannelInfoPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, vm) = await svc.SaveChannelInfoAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectChannelInfo(vm!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 9-11: EmailContent ──────────────────────────────────────────────
    [HttpGet("email-contents/{templateType}")]
    public async Task<IActionResult> GetEmailContent(string templateType, [FromQuery] string? contractCode, [FromQuery] string? customerName)
    {
        var vm = await svc.GetEmailContentAsync(templateType, contractCode, customerName);
        return Ok(new
        {
            vm.TemplateType,
            vm.ContractCode,
            vm.ContractNo,
            vm.CustomerName,
            vm.RecipientEmail,
            vm.LinkUrl,
            otpMasked = string.IsNullOrEmpty(vm.OtpCode) ? "" : "******",
            vm.FinishCustomerName,
            vm.NNTFullName,
            vm.UserNameCreate,
            vm.PhoneNoCreate,
            vm.EMailCreate,
            vm.ApprDTimeUTC,
            vm.FinishedDTimeUTC,
            vm.MailFrom,
            vm.DisplayNameMailFrom,
            logs = vm.Logs.Select(ProjectEmailLog)
        });
    }

    [HttpPost("email-contents/dispatch")]
    public async Task<IActionResult> DispatchEmailContent([FromBody] EmailContentRenderInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.DispatchEmailContentAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectEmailLog(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 12: ESign Notification ──────────────────────────────────────────
    [HttpGet("esign/notifications")]
    public async Task<IActionResult> GetESignNotifications([FromQuery] string? message, [FromQuery] string? contractCode, [FromQuery] string? partyCode)
    {
        var vm = await svc.GetESignNotificationAsync(message, contractCode, partyCode);
        return Ok(new
        {
            vm.MessageCode,
            vm.MessageText,
            vm.SubMessageText,
            vm.Severity,
            vm.ContractCode,
            vm.PartyCode,
            records = vm.Records.Select(ProjectESignNotification)
        });
    }

    [HttpPost("esign/notifications")]
    public async Task<IActionResult> CreateESignNotification([FromBody] ESignNotificationInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateESignNotificationAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectESignNotification(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("esign/notifications/{id:int}/resolve")]
    public async Task<IActionResult> ResolveESignNotification(int id)
    {
        var (ok, msg, data) = await svc.ResolveESignNotificationAsync(id, "api");
        return ok ? Ok(new { ok, msg, data = ProjectESignNotification(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── Projections (đủ cột chống lỗi câm §12) ──────────────────────────
    private static object ProjectCustomerWave4(CustomerWave4Vm vm)
    {
        var c = vm.Customer;
        var e = vm.Extended;
        return new
        {
            c.Id,
            c.CustomerCodeSys,
            c.CustomerCode,
            c.CustomerName,
            c.CustomerNameEN,
            c.CustomerType,
            c.CustomerTypeName,
            c.CustomerGrpCode,
            c.CustomerGrpName,
            c.CustomerSourceCode,
            c.CustomerSourceName,
            e.CustomerSourceNameActual,
            c.CustomerGender,
            c.CustomerPhoneNo,
            c.CustomerMobilePhone,
            c.CustomerAddress,
            c.CustomerEmail,
            c.CustomerDateOfBirth,
            c.ProvinceCode,
            c.ProvinceName,
            c.DistrictCode,
            c.DistrictName,
            c.WardCode,
            c.WardName,
            c.AreaCode,
            c.AreaName,
            c.GovIDType,
            c.GovIDCardNo,
            e.GovIDCardDate,
            e.GovIDCardPlace,
            c.TaxCode,
            c.MST,
            c.BankCode,
            c.BankName,
            c.BankAccountNo,
            c.RepresentName,
            c.RepresentPosition,
            c.UserCodeOwner,
            c.ContactName,
            c.ContactPhone,
            c.ContactEmail,
            c.Fax,
            c.Facebook,
            c.ZaloUserID,
            c.InvoiceCustomerName,
            c.InvoiceOrgName,
            c.InvoiceCustomerAddress,
            c.InvoiceEmailSend,
            c.FlagDealer,
            c.FlagSupplier,
            c.FlagShipper,
            c.FlagEndUser,
            c.FlagBank,
            c.FlagInsurrance,
            c.FlagActive,
            c.Remark,
            e.CustomerAvatarName,
            e.CustomerAvatarPath,
            e.CustomerAvatarSpec,
            e.FlagCustomerAvatarPath,
            e.ListOfCustDynamicFieldValue,
            vm.CustomDataDict,
            e.GLN,
            e.Coordinates,
            e.Network_NNTFullName,
            e.CodeGuid,
            e.LogLUDTimeUTC,
            e.LogLUBy
        };
    }

    private static object ProjectBom(PrdBom b) => new
    {
        b.Id,
        b.OrgID,
        b.OrgIDParent,
        b.NetworkID,
        b.ProductCodeParent,
        b.ProductCode,
        b.Qty,
        b.FlagActive,
        b.mp_ProductCode,
        b.mp_ProductCodeUser,
        b.mp_ProductName,
        b.mp_UPBuy,
        b.mp_UPSell,
        b.LogLUDTimeUTC,
        b.LogLUBy
    };

    private static object ProjectProductOtherInfo(ProductOtherInfoVm vm)
    {
        var p = vm.Product;
        return new
        {
            p.Id,
            p.ProductCode,
            p.ProductCodeUser,
            p.ProductName,
            p.ProductNameEN,
            p.ProductStd,
            p.FlagSerial,
            p.FlagLot,
            p.ProductOrigin,
            p.ProductExpiry,
            p.ProductQuyCach,
            p.ProductMnfUrl,
            p.ProductIntro,
            p.ProductUserGuide,
            p.ProductDrawing,
            p.CustomField1,
            p.CustomField2,
            p.CustomField3,
            p.CustomField4,
            p.CustomField5,
            p.ListOfPrdDynamicFieldValue,
            vm.DynamicValues,
            p.FlagActive,
            p.UPBuy,
            p.UPSell,
            p.ProductGrpCode
        };
    }

    private static object ProjectChannelInfo(ChannelInfoVm vm) => new
    {
        channel = new
        {
            vm.Channel.OrgID,
            vm.Channel.NetworkID,
            vm.Channel.ChannelTypeContract,
            vm.Channel.ChannelTypeOTP,
            vm.Channel.ChannelTypeAccessKey,
            vm.Channel.FlagActive,
            vm.Channel.LogLUDTimeUTC,
            vm.Channel.LogLUBy
        },
        email = new { vm.Email.MailFrom, vm.Email.DisplayNameMailFrom, vm.Email.SubFormCodeEmailContract, vm.Email.SubFormCodeEmailOTP },
        sms = new { vm.Sms.SMSBrandName, vm.Sms.SubFormCodeContractSMS, vm.Sms.SubFormCodeSMSOTP },
        zalo = new { vm.Zalo.ZaloOAID, vm.Zalo.moa_OAName, vm.Zalo.FlagIsConnect, vm.Zalo.SubFormCodeContractPhone },
        vm.TotalSubmissionForms,
        vm.ActiveSubmissionForms
    };

    private static object ProjectEmailLog(EmailContentDispatchLog x) => new
    {
        x.Id,
        x.TemplateType,
        x.ContractCode,
        x.ContractNo,
        x.CustomerName,
        x.RecipientEmail,
        x.Subject,
        x.LinkUrl,
        otpMasked = string.IsNullOrEmpty(x.OtpCode) ? "" : "******",
        x.FinishCustomerName,
        x.NNTFullName,
        x.UserNameCreate,
        x.PhoneNoCreate,
        x.EMailCreate,
        x.RenderedHtml,
        x.DispatchStatus,
        x.CreateBy,
        x.CreatedAt
    };

    private static object ProjectESignNotification(ESignNotificationRecord x) => new
    {
        x.Id,
        x.ContractCode,
        x.PartyCode,
        x.UserToken,
        x.MessageCode,
        x.MessageText,
        x.SubMessageText,
        x.Severity,
        x.IsResolved,
        x.CreateBy,
        x.CreatedAt,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };
}
