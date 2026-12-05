using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// 1-4. Sys_User (ChangePassword, ShowPopupChangePassword, ShowPopupChangePasswordCheckOld, StopService)
// ═══════════════════════════════════════════════════════════════════════
public class SysUserWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/Sys_User/ChangePassword")]
    public async Task<IActionResult> ChangePassword(string? usercode)
    {
        var users = await svc.ListUsersAsync();
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode) ? (users.FirstOrDefault()?.UserCode ?? "admin@htc.vn") : usercode.Trim();
        return View("~/Views/SysUser/ChangePassword.cshtml");
    }

    [HttpPost("/Sys_User/ChangePassword"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePasswordPost(ChangePasswordInput input)
    {
        input.Actor = "web";
        var (ok, msg) = await svc.ChangePasswordAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ChangePassword), new { usercode = input.UserCode });
    }

    [HttpGet("/Sys_User/ShowPopupChangePassword")]
    [HttpPost("/Sys_User/ShowPopupChangePassword")]
    public async Task<IActionResult> ShowPopupChangePassword(string? usercode)
    {
        var users = await svc.ListUsersAsync();
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode) ? (users.FirstOrDefault()?.UserCode ?? "admin@htc.vn") : usercode.Trim();
        return View("~/Views/SysUser/ShowPopupChangePassword.cshtml");
    }

    [HttpGet("/Sys_User/ShowPopupChangePasswordCheckOld")]
    [HttpPost("/Sys_User/ShowPopupChangePasswordCheckOld")]
    public async Task<IActionResult> ShowPopupChangePasswordCheckOld(string? usercode)
    {
        var users = await svc.ListUsersAsync();
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode) ? (users.FirstOrDefault()?.UserCode ?? "admin@htc.vn") : usercode.Trim();
        return View("~/Views/SysUser/ShowPopupChangePasswordCheckOld.cshtml");
    }

    [HttpPost("/Sys_User/ChangePasswordCheckOld"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePasswordCheckOld(ChangePasswordInput input)
    {
        input.Actor = "web";
        var (ok, msg) = await svc.ChangePasswordCheckOldAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowPopupChangePasswordCheckOld), new { usercode = input.UserCode });
    }

    [HttpGet("/Sys_User/StopService")]
    public async Task<IActionResult> StopService(string? usercode)
    {
        return View("~/Views/SysUser/StopService.cshtml", await svc.GetStopServicePageAsync(usercode));
    }

    [HttpPost("/Sys_User/StopService/SaveDraft"), ValidateAntiForgeryToken]
    public async Task<IActionResult> StopServiceSaveDraft(StopServiceInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SaveStopServiceDraftAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(StopService), new { usercode = input.UserCode });
    }

    [HttpPost("/Sys_User/StopService/Submit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> StopServiceSubmit(StopServiceInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.SubmitStopServiceAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(StopService), new { usercode = input.UserCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 5-6. Dashboard (DashboardLicense, DashboardSummary)
// ═══════════════════════════════════════════════════════════════════════
public class DashboardWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/Dashboard/DashboardLicense")]
    public async Task<IActionResult> DashboardLicense(string? mst)
        => View("~/Views/Dashboard/DashboardLicense.cshtml", await svc.GetDashboardAsync(mst));

    [HttpPost("/Dashboard/SaveLicense"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLicense(InvoiceLicenseInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpsertLicenseAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(DashboardLicense), new { mst = input.MST });
    }

    [HttpGet("/Dashboard/DashboardSummary")]
    public async Task<IActionResult> DashboardSummary(string? mst, string? usercode)
        => View("~/Views/Dashboard/DashboardSummary.cshtml", await svc.GetDashboardAsync(mst, usercode));
}

// ═══════════════════════════════════════════════════════════════════════
// 7. Notification (Setting)
// ═══════════════════════════════════════════════════════════════════════
public class NotificationWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/Notification/Setting")]
    public async Task<IActionResult> Setting(string? usercode)
        => View("~/Views/Notification/Setting.cshtml", await svc.GetNotificationSettingAsync(usercode));

    [HttpPost("/Notification/Setting"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSetting(
        string? userCode,
        string? networkId,
        bool sound,
        bool popup,
        List<string>? solutionCodes,
        List<string>? solutionNames,
        List<string>? typeCodes,
        List<string>? descriptions,
        List<string>? enabledCodes)
    {
        var enabledSet = (enabledCodes ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = new List<NotificationSettingItemInput>();
        var codes = solutionCodes ?? [];
        for (int i = 0; i < codes.Count; i++)
        {
            var sc = codes[i];
            if (string.IsNullOrWhiteSpace(sc)) continue;
            items.Add(new NotificationSettingItemInput
            {
                SolutionCode = sc,
                SolutionName = solutionNames != null && i < solutionNames.Count ? solutionNames[i] : sc,
                TypeCode = typeCodes != null && i < typeCodes.Count ? typeCodes[i] : null,
                Description = descriptions != null && i < descriptions.Count ? descriptions[i] : null,
                Enable = enabledSet.Contains(sc)
            });
        }
        var (ok, msg, _) = await svc.SaveNotificationSettingAsync(new NotificationSettingSaveInput
        {
            UserCode = userCode,
            NetworkId = networkId,
            Sound = sound,
            Popup = popup,
            Items = items,
            Actor = "web"
        }, partial: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Setting), new { usercode = userCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 8-9. Mst_Product (SearchProduct, BindDataOrd_Ord_OrderPO)
// ═══════════════════════════════════════════════════════════════════════
public class MstProductWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/Mst_Product/SearchProduct")]
    [HttpPost("/Mst_Product/SearchProduct")]
    [HttpGet("/Mst_Product/GetSearch")]
    public async Task<IActionResult> SearchProduct(
        string? productCodeUserName,
        string? productGrpCode,
        string? ckbproduct,
        string? ckbservices,
        string? ckbcombo,
        string? flagActive,
        string? attributeCode,
        string? attributeValue,
        int page = 0,
        int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        var filter = new ProductPopupSearchFilter
        {
            ProductCodeUserName = productCodeUserName,
            ProductGrpCode = productGrpCode,
            CkbProduct = ckbproduct == "1" || ckbproduct == "true",
            CkbServices = ckbservices == "1" || ckbservices == "true",
            CkbCombo = ckbcombo == "1" || ckbcombo == "true",
            FlagActive = active,
            AttributeCode = attributeCode,
            AttributeValue = attributeValue,
            Page = page,
            PageSize = recordcount
        };
        return View("~/Views/MstProduct/SearchProduct.cshtml", await svc.SearchProductsPopupAsync(filter));
    }

    [HttpGet("/Mst_Product/BindDataOrd_Ord_OrderPO")]
    public async Task<IActionResult> BindDataOrd_Ord_OrderPO(string? keyword, string? ordStatus, int page = 0, int recordcount = 20)
        => View("~/Views/MstProduct/BindDataOrd_Ord_OrderPO.cshtml", await svc.SearchOrderPOsAsync(keyword, ordStatus, page, recordcount));

    [HttpPost("/Mst_Product/OrderPOCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrderPO(OrdOrderPOInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateOrderPOAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataOrd_Ord_OrderPO));
    }

    [HttpPost("/Mst_Product/OrderPOApprove"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveOrderPO(string orderPoNo)
    {
        var (ok, msg, _) = await svc.ApproveOrderPOAsync(orderPoNo, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataOrd_Ord_OrderPO));
    }

    [HttpPost("/Mst_Product/OrderPODelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOrderPO(string orderPoNo)
    {
        var (ok, msg) = await svc.DeleteOrderPOAsync(orderPoNo);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataOrd_Ord_OrderPO));
    }

    [HttpGet("/Mst_Product/OrderPOExport")]
    public async Task<IActionResult> ExportOrderPO(string? keyword, string? ordStatus)
    {
        var bytes = await svc.ExportOrderPOsCsvAsync(keyword, ordStatus);
        return File(bytes, "text/csv; charset=utf-8", $"OrderPO-{DateTime.Now:yyyyMMdd}.csv");
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 10. Mst_Customer (BindDataZaloCustomerInfo)
// ═══════════════════════════════════════════════════════════════════════
public class MstCustomerWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/Mst_Customer/BindDataZaloCustomerInfo")]
    [HttpPost("/Mst_Customer/SearchZaloCustomer")]
    public async Task<IActionResult> BindDataZaloCustomerInfo(string? txtSearch)
        => View("~/Views/MstCustomer/BindDataZaloCustomerInfo.cshtml", await svc.SearchZaloCustomersAsync(txtSearch));

    [HttpPost("/Mst_Customer/UpsertZaloUser"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpsertZaloUser(ZaloCustomerInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpsertZaloCustomerAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataZaloCustomerInfo));
    }

    [HttpPost("/Mst_Customer/BindZaloUserId"), ValidateAntiForgeryToken]
    public async Task<IActionResult> BindZaloUserId(string customerCode, string zaloUserId)
    {
        var (ok, msg, _) = await svc.BindZaloUserToCustomerAsync(customerCode, zaloUserId, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataZaloCustomerInfo));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 11-12. ESign (CustomerSign, ShowModalPopupPartySign_QRCode)
// ═══════════════════════════════════════════════════════════════════════
public class ESignWave3Controller(ITurboBWave3Service svc) : Controller
{
    [HttpGet("/ESign/CustomerSign")]
    public async Task<IActionResult> CustomerSign(string? id, string? token, string? contractCode)
        => View("~/Views/ESign/CustomerSign.cshtml", await svc.GetCustomerSigningModelAsync(token ?? id ?? contractCode));

    [HttpPost("/ESign/CustomerSign"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CustomerSignSubmit(CustomerSignSubmitInput input)
    {
        var (ok, msg, _) = await svc.SubmitCustomerSignAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CustomerSign), new { token = input.UserToken });
    }

    [HttpGet("/ESign/ShowModalPopupPartySign_QRCode")]
    public async Task<IActionResult> ShowModalPopupPartySign_QRCode(string? contractcode)
        => View("~/Views/ESign/ShowModalPopupPartySign_QRCode.cshtml", await svc.GetPartyOtpModalAsync(contractcode));

    [HttpPost("/ESign/ShowModalPopupPartySign_QRCode"), ValidateAntiForgeryToken]
    public async Task<IActionResult> GeneratePartyOtp(GeneratePartyOtpInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.GeneratePartyOtpAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowModalPopupPartySign_QRCode), new { contractcode = input.ContractCode });
    }

    [HttpPost("/ESign/VerifyPartyOtp"), ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPartyOtp(string contractCode, string? userCodeSign, string otpCode)
    {
        var (ok, msg, _) = await svc.VerifyPartyOtpAsync(contractCode, userCodeSign, otpCode, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowModalPopupPartySign_QRCode), new { contractcode = contractCode });
    }
}
