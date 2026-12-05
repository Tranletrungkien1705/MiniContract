using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// 1-2. Home (About, Contact)
// ═══════════════════════════════════════════════════════════════════════
public class HomeWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/Home/About")]
    [HttpGet("/About")]
    public async Task<IActionResult> About()
    {
        var vm = await svc.GetHomeAboutAsync();
        ViewBag.Message = vm.Message;
        return View("~/Views/Home/About.cshtml", vm);
    }

    [HttpGet("/Home/Contact")]
    [HttpGet("/Contact")]
    public async Task<IActionResult> Contact()
    {
        var vm = await svc.GetHomeContactAsync();
        ViewBag.Message = vm.Message;
        return View("~/Views/Home/Contact.cshtml", vm);
    }

    [HttpPost("/Home/Contact"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ContactPost(HomeContactInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateContactInquiryAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Contact));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 3-5. Mst_Customer (MainInformation, AdditionalInformation, Modals)
// ═══════════════════════════════════════════════════════════════════════
public class MstCustomerWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/Mst_Customer/MainInformation")]
    public async Task<IActionResult> MainInformation(string? customerCodeSys, string? customerCode)
        => View("~/Views/MstCustomer/MainInformation.cshtml", await svc.GetCustomerWave4Async(customerCodeSys, customerCode));

    [HttpPost("/Mst_Customer/MainInformation"), ValidateAntiForgeryToken]
    public async Task<IActionResult> MainInformationPost(CustomerMainInfoInput input)
    {
        input.Actor = "web";
        var (ok, msg, vm) = await svc.SaveCustomerMainInfoAsync(input, partial: false, standalone: true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(MainInformation), new
        {
            customerCodeSys = vm?.Customer.CustomerCodeSys ?? input.CustomerCodeSys,
            customerCode = vm?.Customer.CustomerCode ?? input.CustomerCode
        });
    }

    [HttpGet("/Mst_Customer/AdditionalInformation")]
    public async Task<IActionResult> AdditionalInformation(string? customerCodeSys, string? customerCode)
        => View("~/Views/MstCustomer/AdditionalInformation.cshtml", await svc.GetCustomerWave4Async(customerCodeSys, customerCode));

    [HttpPost("/Mst_Customer/AdditionalInformation"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AdditionalInformationPost(
        CustomerAdditionalInfoInput input,
        string[]? dynCodes,
        string[]? dynVals)
    {
        input.Actor = "web";
        if (dynCodes != null && dynCodes.Length > 0)
        {
            var dict = new Dictionary<string, string>();
            for (int i = 0; i < dynCodes.Length; i++)
            {
                var c = (dynCodes[i] ?? "").Trim();
                if (string.IsNullOrEmpty(c)) continue;
                dict[c] = dynVals != null && i < dynVals.Length ? (dynVals[i] ?? "").Trim() : "";
            }
            input.DynamicValues = dict;
        }
        var (ok, msg, vm) = await svc.SaveCustomerAdditionalInfoAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(AdditionalInformation), new
        {
            customerCodeSys = vm?.Customer.CustomerCodeSys ?? input.CustomerCodeSys,
            customerCode = vm?.Customer.CustomerCode ?? input.CustomerCode
        });
    }

    [HttpGet("/Mst_Customer/Modals")]
    public async Task<IActionResult> Modals(string? customerCodeSys, string? customerCode)
        => View("~/Views/MstCustomer/Modals.cshtml", await svc.GetCustomerWave4Async(customerCodeSys, customerCode));

    [HttpPost("/Mst_Customer/Customer_DynamicField_Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DynamicFieldCreate(CustomerDynamicFieldInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateCustomerDynamicFieldAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modals));
    }

    [HttpPost("/Mst_Customer/Customer_DynamicField_Update"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DynamicFieldUpdate(CustomerDynamicFieldInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateCustomerDynamicFieldAsync(input.Code, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modals));
    }

    [HttpPost("/Mst_Customer/Customer_Check"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CustomerCheck(CustomerCheckInput input)
    {
        var res = await svc.CheckCustomerDuplicateAsync(input);
        TempData[res.Action == "1" ? "Error" : "Success"] = res.Action == "1"
            ? $"{res.Messages} (Mã KH: {res.CustomerCode})"
            : "Không phát hiện khách hàng trùng SĐT / Email / MST.";
        return RedirectToAction(nameof(Modals));
    }

    [HttpPost("/Mst_Customer/AddCustomerGroup"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCustomerGroup(QuickCustomerGroupInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.QuickAddCustomerGroupAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modals));
    }

    [HttpPost("/Mst_Customer/AddCustomerSource"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCustomerSource(QuickCustomerSourceInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.QuickAddCustomerSourceAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modals));
    }

    [HttpPost("/Mst_Customer/AddArea"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddArea(QuickAreaInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.QuickAddAreaAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modals));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 6-7. Mst_Product (GetBOM, ProductOtherInformation)
// ═══════════════════════════════════════════════════════════════════════
public class MstProductWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/Mst_Product/GetBOM")]
    public async Task<IActionResult> GetBOM(string? productCodeParent, string? keyword)
        => View("~/Views/MstProduct/GetBOM.cshtml", await svc.GetBomPageAsync(productCodeParent, keyword));

    [HttpPost("/Mst_Product/GetBOM"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBOM(PrdBomUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpsertBomItemAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetBOM), new { productCodeParent = input.ProductCodeParent });
    }

    [HttpPost("/Mst_Product/DeleteBOM"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBOM(string productCodeParent, string productCode)
    {
        var (ok, msg) = await svc.DeleteBomItemAsync(productCodeParent, productCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetBOM), new { productCodeParent });
    }

    [HttpGet("/Mst_Product/ProductOtherInformation")]
    public async Task<IActionResult> ProductOtherInformation(string? productCode)
        => View("~/Views/MstProduct/ProductOtherInformation.cshtml", await svc.GetProductOtherInfoAsync(productCode));

    [HttpPost("/Mst_Product/ProductOtherInformation"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductOtherInformationPost(
        ProductOtherInfoInput input,
        string[]? dynKeys,
        string[]? dynVals)
    {
        input.Actor = "web";
        if (dynKeys != null && dynKeys.Length > 0)
        {
            var dict = new Dictionary<string, string>();
            for (int i = 0; i < dynKeys.Length; i++)
            {
                var k = (dynKeys[i] ?? "").Trim();
                if (!string.IsNullOrEmpty(k))
                    dict[k] = dynVals != null && i < dynVals.Length ? (dynVals[i] ?? "").Trim() : "";
            }
            input.DynamicValues = dict;
        }
        var (ok, msg, _) = await svc.SaveProductOtherInfoAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ProductOtherInformation), new { productCode = input.ProductCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 8. Mst_Channel (Mst_Channel_Info)
// ═══════════════════════════════════════════════════════════════════════
public class MstChannelWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/Mst_Channel/Mst_Channel_Info")]
    public async Task<IActionResult> Mst_Channel_Info()
        => View("~/Views/MstChannel/Mst_Channel_Info.cshtml", await svc.GetChannelInfoAsync());

    [HttpPost("/Mst_Channel/Mst_Channel_Info"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveChannelInfo(ChannelInfoPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SaveChannelInfoAsync(input, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Mst_Channel_Info));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 9-11. EmailContent (GuiDoiTac, GuiOTP, KetThucHD)
// ═══════════════════════════════════════════════════════════════════════
public class EmailContentWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/EmailContent/GuiDoiTac")]
    public async Task<IActionResult> GuiDoiTac(string? contractCode, string? customerName, string? link)
        => View("~/Views/EmailContent/GuiDoiTac.cshtml",
            await svc.GetEmailContentAsync("GuiDoiTac", contractCode, customerName, link));

    [HttpGet("/EmailContent/GuiOTP")]
    public async Task<IActionResult> GuiOTP(string? contractCode, string? customerName, string? otpcode)
        => View("~/Views/EmailContent/GuiOTP.cshtml",
            await svc.GetEmailContentAsync("GuiOTP", contractCode, customerName, otpCode: otpcode));

    [HttpGet("/EmailContent/KetThucHD")]
    public async Task<IActionResult> KetThucHD(string? contractCode, string? customerName, string? link, string? finishcustomername)
        => View("~/Views/EmailContent/KetThucHD.cshtml",
            await svc.GetEmailContentAsync("KetThucHD", contractCode, customerName, link, finishCustomerName: finishcustomername));

    [HttpPost("/EmailContent/Dispatch"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Dispatch(EmailContentRenderInput input)
    {
        input.Actor = "web";
        var (ok, msg, data) = await svc.DispatchEmailContentAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        var action = data?.TemplateType ?? input.TemplateType;
        return RedirectToAction(action switch
        {
            "GuiOTP" => nameof(GuiOTP),
            "KetThucHD" => nameof(KetThucHD),
            _ => nameof(GuiDoiTac)
        }, new { contractCode = input.ContractCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 12. ESign (Notification)
// ═══════════════════════════════════════════════════════════════════════
public class ESignWave4Controller(ITurboBWave4Service svc) : Controller
{
    [HttpGet("/ESign/Notification")]
    [HttpGet("/ESign/ReturnResultPage")]
    public async Task<IActionResult> Notification(string? message, string? contractCode, string? partyCode)
    {
        var vm = await svc.GetESignNotificationAsync(message, contractCode, partyCode);
        ViewBag.MessageText = vm.MessageText;
        ViewBag.SubMessageText = vm.SubMessageText;
        return View("~/Views/ESign/Notification.cshtml", vm);
    }

    [HttpPost("/ESign/Notification"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNotification(ESignNotificationInput input)
    {
        input.Actor = "web";
        var (ok, msg, data) = await svc.CreateESignNotificationAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Notification), new
        {
            message = data?.MessageCode ?? input.MessageCode,
            contractCode = input.ContractCode,
            partyCode = input.PartyCode
        });
    }

    [HttpPost("/ESign/Notification/Resolve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveNotification(int id)
    {
        var (ok, msg, data) = await svc.ResolveESignNotificationAsync(id, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Notification), new
        {
            message = data?.MessageCode,
            contractCode = data?.ContractCode
        });
    }
}
