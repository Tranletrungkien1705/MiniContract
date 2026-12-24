using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API v1 cho 12 màn Turbo-B Wave 3:
/// - Sys_User (ChangePassword, ChangePasswordCheckOld, StopService)
/// - Dashboard (DashboardLicense, DashboardSummary)
/// - Notification (Setting)
/// - Mst_Product (SearchProduct, BindDataOrd_Ord_OrderPO)
/// - Mst_Customer (BindDataZaloCustomerInfo)
/// - ESign (CustomerSign, ShowModalPopupPartySign_QRCode)
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave3Controller(ITurboBWave3Service svc) : ControllerBase
{
    private IActionResult FailNotFoundOrBadRequest(string msg)
        => msg.Contains("Không tìm thấy", StringComparison.OrdinalIgnoreCase)
           || msg.Contains("Sys_User_CheckDB_UserCodeNotFound", StringComparison.OrdinalIgnoreCase)
            ? NotFound(new { error = msg })
            : BadRequest(new { error = msg });

    // ── 1-3: Sys_User ChangePassword / ChangePasswordCheckOld ───────────
    [HttpPost("sys-users/change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordInput input)
    {
        input.Actor ??= "api";
        var (ok, msg) = await svc.ChangePasswordAsync(input);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("sys-users/change-password-check-old")]
    public async Task<IActionResult> ChangePasswordCheckOld([FromBody] ChangePasswordInput input)
    {
        input.Actor ??= "api";
        var (ok, msg) = await svc.ChangePasswordCheckOldAsync(input);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 4: Sys_User StopService ─────────────────────────────────────────
    [HttpGet("sys-users/stop-service")]
    public async Task<IActionResult> GetStopServices([FromQuery] string? userCode)
    {
        var vm = await svc.GetStopServicePageAsync(userCode);
        return Ok(new
        {
            vm.SelectedUserCode,
            vm.ReasonCatalog,
            requests = vm.Requests.Select(ProjectStopService)
        });
    }

    [HttpGet("sys-users/stop-service/{id:int}")]
    public async Task<IActionResult> GetStopServiceById(int id)
    {
        var row = await svc.GetStopServiceByIdAsync(id);
        return row == null ? NotFound(new { error = $"Không tìm thấy yêu cầu ngừng dịch vụ #{id}." }) : Ok(ProjectStopService(row));
    }

    [HttpPost("sys-users/stop-service/draft")]
    public async Task<IActionResult> SaveStopServiceDraft([FromBody] StopServiceInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SaveStopServiceDraftAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectStopService(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("sys-users/stop-service/submit")]
    public async Task<IActionResult> SubmitStopService([FromBody] StopServiceInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.SubmitStopServiceAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectStopService(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPut("sys-users/stop-service/{id:int}")]
    [HttpPatch("sys-users/stop-service/{id:int}")]
    public async Task<IActionResult> PatchStopService(int id, [FromBody] StopServicePatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.PatchStopServiceAsync(id, input);
        return ok ? Ok(new { ok, msg, data = ProjectStopService(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 5-6: DashboardSummary & DashboardLicense ────────────────────────
    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetDashboardSummary([FromQuery] string? mst, [FromQuery] string? userCode)
    {
        var vm = await svc.GetDashboardAsync(mst, userCode);
        return Ok(new
        {
            vm.MST,
            vm.Today,
            vm.ContractCreateDate,
            vm.ContractPending,
            vm.ContractDateInDay,
            vm.ValInDay,
            vm.ContractDateInWeek,
            vm.ValInWeek,
            vm.ContractDateInMonth,
            vm.ValInMonth,
            vm.ContractDateInYear,
            vm.ValInYear,
            vm.ContractCreatePending,
            vm.PendingForUser,
            vm.PendingForOther,
            summaryRows = vm.SummaryRows.Select(r => new
            {
                r.MST,
                r.ReportType,
                r.TotalValExchange,
                r.TotalQtyContract,
                r.TotalQty,
                r.TotalQtyIssued,
                r.TotalQtyUsed,
                r.TotalQtyCancel,
                r.QtyRemain
            }),
            licenses = vm.Licenses.Select(ProjectLicense)
        });
    }

    [HttpGet("dashboard/license")]
    public async Task<IActionResult> GetDashboardLicense([FromQuery] string? mst)
    {
        var vm = await svc.GetDashboardAsync(mst);
        return Ok(new { vm.MST, licenses = vm.Licenses.Select(ProjectLicense) });
    }

    [HttpPost("dashboard/license")]
    public async Task<IActionResult> UpsertLicense([FromBody] InvoiceLicenseInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertLicenseAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectLicense(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("dashboard/license/{mst}")]
    [HttpPatch("dashboard/license/{mst}")]
    public async Task<IActionResult> PatchLicense(string mst, [FromBody] InvoiceLicensePatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.PatchLicenseAsync(mst, input);
        return ok ? Ok(new { ok, msg, data = ProjectLicense(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 7: Notification/Setting ─────────────────────────────────────────
    [HttpGet("notifications/setting")]
    public async Task<IActionResult> GetNotificationSetting([FromQuery] string? userCode)
    {
        var vm = await svc.GetNotificationSettingAsync(userCode);
        return Ok(ProjectNotificationSetting(vm));
    }

    [HttpPut("notifications/setting")]
    [HttpPatch("notifications/setting")]
    public async Task<IActionResult> SaveNotificationSetting([FromBody] NotificationSettingSaveInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, vm) = await svc.SaveNotificationSettingAsync(input, partial: true);
        return ok ? Ok(new { ok, msg, data = ProjectNotificationSetting(vm) }) : BadRequest(new { error = msg });
    }

    // ── 8: Mst_Product/SearchProduct ────────────────────────────────────
    [HttpGet("products/search-popup")]
    public async Task<IActionResult> SearchProductsPopup(
        [FromQuery] string? productCodeUserName,
        [FromQuery] string? productGrpCode,
        [FromQuery] bool ckbProduct = false,
        [FromQuery] bool ckbServices = false,
        [FromQuery] bool ckbCombo = false,
        [FromQuery] bool? flagActive = null,
        [FromQuery] string? attributeCode = null,
        [FromQuery] string? attributeValue = null,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 20)
    {
        var vm = await svc.SearchProductsPopupAsync(new ProductPopupSearchFilter
        {
            ProductCodeUserName = productCodeUserName,
            ProductGrpCode = productGrpCode,
            CkbProduct = ckbProduct,
            CkbServices = ckbServices,
            CkbCombo = ckbCombo,
            FlagActive = flagActive,
            AttributeCode = attributeCode,
            AttributeValue = attributeValue,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new
        {
            vm.Result.TotalCount,
            vm.Result.Page,
            vm.Result.PageSize,
            vm.Result.TotalPages,
            items = vm.Result.Items.Select(p => new
            {
                p.Id,
                p.ProductCode,
                p.ProductCodeUser,
                p.ProductName,
                p.ProductType,
                p.ProductGrpCode,
                p.BrandCode,
                p.UnitCode,
                p.ProductLevelSys,
                p.ProductCodeBase,
                p.ProductCodeRoot,
                p.NetworkID,
                p.FlagBuy,
                p.FlagSell,
                p.UPBuy,
                p.UPSell,
                p.QtyEffSt,
                p.FlagActive,
                attributes = p.Attributes.Select(a => new { a.AttributeCode, a.AttributeName, a.AttributeValue })
            })
        });
    }

    // ── 9: Mst_Product/BindDataOrd_Ord_OrderPO ──────────────────────────
    [HttpGet("order-pos")]
    public async Task<IActionResult> ListOrderPOs([FromQuery] string? q, [FromQuery] string? ordStatus, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var vm = await svc.SearchOrderPOsAsync(q, ordStatus, page, pageSize);
        return Ok(new
        {
            vm.Page.TotalCount,
            vm.Page.Page,
            vm.Page.PageSize,
            vm.Page.TotalPages,
            vm.SumTotalValOrdActual,
            vm.SumTotalValDiscountActual,
            vm.SumTotalPriceAfterDiscount,
            vm.SumTotalValPaid,
            vm.SumTotalValRemain,
            items = vm.Page.Items.Select(ProjectOrderPO)
        });
    }

    [HttpGet("order-pos/{orderPoNo}")]
    public async Task<IActionResult> GetOrderPO(string orderPoNo)
    {
        var row = await svc.GetOrderPOAsync(orderPoNo);
        return row == null ? NotFound(new { error = $"Không tìm thấy đơn hàng '{orderPoNo}'." }) : Ok(ProjectOrderPO(row));
    }

    [HttpPost("order-pos")]
    public async Task<IActionResult> CreateOrderPO([FromBody] OrdOrderPOInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateOrderPOAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectOrderPO(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("order-pos/{orderPoNo}")]
    [HttpPatch("order-pos/{orderPoNo}")]
    public async Task<IActionResult> UpdateOrderPO(string orderPoNo, [FromBody] OrdOrderPOPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateOrderPOAsync(orderPoNo, input);
        return ok ? Ok(new { ok, msg, data = ProjectOrderPO(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("order-pos/{orderPoNo}/approve")]
    public async Task<IActionResult> ApproveOrderPO(string orderPoNo)
    {
        var (ok, msg, data) = await svc.ApproveOrderPOAsync(orderPoNo, "api");
        return ok ? Ok(new { ok, msg, data = ProjectOrderPO(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("order-pos/{orderPoNo}")]
    public async Task<IActionResult> DeleteOrderPO(string orderPoNo)
    {
        var (ok, msg) = await svc.DeleteOrderPOAsync(orderPoNo);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 10: Mst_Customer/BindDataZaloCustomerInfo ───────────────────────
    [HttpGet("customers/zalo-info")]
    public async Task<IActionResult> ListZaloCustomers([FromQuery] string? txtSearch)
    {
        var vm = await svc.SearchZaloCustomersAsync(txtSearch);
        return Ok(new { vm.ZaloOAID, items = vm.Users.Select(ProjectZaloUser) });
    }

    [HttpGet("customers/zalo-info/{userId}")]
    public async Task<IActionResult> GetZaloCustomer(string userId)
    {
        var row = await svc.GetZaloCustomerAsync(userId);
        return row == null ? NotFound(new { error = $"Không tìm thấy Zalo user '{userId}'." }) : Ok(ProjectZaloUser(row));
    }

    [HttpPost("customers/zalo-info")]
    public async Task<IActionResult> UpsertZaloCustomer([FromBody] ZaloCustomerInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertZaloCustomerAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectZaloUser(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("customers/zalo-info/{userId}")]
    [HttpPatch("customers/zalo-info/{userId}")]
    public async Task<IActionResult> PatchZaloCustomer(string userId, [FromBody] ZaloCustomerPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.PatchZaloCustomerAsync(userId, input);
        return ok ? Ok(new { ok, msg, data = ProjectZaloUser(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpPost("customers/{customerCode}/bind-zalo")]
    public async Task<IActionResult> BindZaloUser(string customerCode, [FromBody] BindZaloRequest req)
    {
        var (ok, msg, customer) = await svc.BindZaloUserToCustomerAsync(customerCode, req.ZaloUserID, req.Actor ?? "api");
        return ok
            ? Ok(new { ok, msg, customer = new { customer!.Id, customer.CustomerCode, customer.CustomerCodeSys, customer.CustomerName, customer.ZaloUserID } })
            : FailNotFoundOrBadRequest(msg);
    }

    // ── 11-12: ESign CustomerSign & ShowModalPopupPartySign_QRCode ──────
    [AllowAnonymous]
    [HttpGet("esign/customer-sign")]
    public async Task<IActionResult> GetCustomerSign([FromQuery] string? token)
    {
        var vm = await svc.GetCustomerSigningModelAsync(token);
        if (!string.IsNullOrEmpty(vm.ErrorMessage)) return NotFound(new { error = vm.ErrorMessage });
        return Ok(ProjectSigningVm(vm));
    }

    /// <summary>Khách đọc nội dung hợp đồng trước khi ký, chỉ bằng đúng mã ký của mình.</summary>
    [AllowAnonymous]
    [HttpGet("esign/customer-sign/pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> GetCustomerSignPdf([FromQuery] string? token, [FromServices] IContractExportService export)
    {
        var id = await svc.OpenContractForSignerAsync(token);
        var bytes = id is null ? null : await export.ExportSingleContractPdfAsync(id.Value);
        if (bytes is null) return NotFound();
        Response.Headers.ContentDisposition = "inline; filename=\"HopDong.pdf\"";
        return File(bytes, "application/pdf");
    }

    [AllowAnonymous]
    [HttpPost("esign/customer-sign")]
    public async Task<IActionResult> SubmitCustomerSign([FromBody] CustomerSignSubmitInput input)
    {
        var (ok, msg, vm) = await svc.SubmitCustomerSignAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectSigningVm(vm) }) : BadRequest(new { error = msg });
    }

    [HttpGet("esign/verify-otp")]
    public async Task<IActionResult> ListPartyOtps([FromQuery] string? contractCode)
    {
        var vm = await svc.GetPartyOtpModalAsync(contractCode);
        return Ok(new { vm.ContractCode, vm.UserCodeSign, vm.PartyCode, otps = vm.Otps.Select(ProjectVerifyOtp) });
    }

    [HttpPost("esign/qr-otp")]
    public async Task<IActionResult> GeneratePartyOtp([FromBody] GeneratePartyOtpInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.GeneratePartyOtpAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectVerifyOtp(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [AllowAnonymous]
    [HttpPost("esign/verify-otp")]
    public async Task<IActionResult> VerifyPartyOtp([FromBody] VerifyOtpRequest req)
    {
        var (ok, msg, data) = await svc.VerifyPartyOtpAsync(req.ContractCode, req.UserCodeSign, req.OtpCode, req.Actor ?? "api");
        // API không cần đăng nhập: không trả mã ký nằm trong nội dung QR.
        return ok ? Ok(new { ok, msg, data = new { data!.ContractCode, data.PartyCode, data.VerifiedAt } }) : BadRequest(new { error = msg });
    }

    // ── Projection Helpers (100% cột nguồn) ─────────────────────────────
    private static object ProjectStopService(SysUserStopService x) => new
    {
        x.Id,
        x.UserCode,
        x.MST,
        x.UserName,
        x.ServiceStopReason,
        x.ServiceStopDetails,
        x.RequestStatus,
        x.SignData,
        x.SignedBy,
        x.SignedAt,
        x.SubmittedAt,
        x.Remark,
        x.CreateBy,
        x.CreatedAt,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectLicense(InvoiceLicense x) => new
    {
        x.Id,
        x.MST,
        x.NetworkID,
        x.PackageId,
        x.TotalQty,
        x.TotalQtyIssued,
        x.TotalQtyUsed,
        x.TotalQtyCancel,
        x.Qty,
        x.QtyRemain,
        x.StartDate,
        x.EndDate,
        x.LicStatus,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectNotificationSetting(NotificationSettingPageVm vm) => new
    {
        vm.Setting.Id,
        vm.Setting.UserId,
        vm.Setting.UserCode,
        vm.Setting.NetworkId,
        vm.Setting.Sound,
        vm.Setting.Popup,
        vm.Setting.LogLUDTimeUTC,
        vm.Setting.LogLUBy,
        solutionItems = vm.SolutionItems.Select(i => new { i.SolutionCode, i.SolutionName, i.TypeCode, i.Description, i.Enable }),
        systemItems = vm.SystemItems.Select(i => new { i.SolutionCode, i.SolutionName, i.TypeCode, i.Description, i.Enable })
    };

    private static object ProjectOrderPO(OrdOrderPO x) => new
    {
        x.Id,
        x.OrderPONo,
        x.AreaCode,
        x.AreaName,
        x.DealerCode,
        x.mdls_DealerSubName,
        x.CustomerCode,
        x.ProductCode,
        x.ProductName,
        x.TotalValOrdActual,
        x.TotalValDiscountActual,
        x.TotalPriceAfterDiscount,
        x.TotalValPaid,
        x.TotalValRemain,
        x.OrdStatus,
        x.OrderDate,
        x.Remark,
        x.CreateBy,
        x.ApprovedBy,
        x.ApprovedDTimeUTC,
        x.CreatedAt,
        x.UpdatedAt
    };

    private static object ProjectZaloUser(ZaloCustomerInfo x) => new
    {
        x.Id,
        x.ZaloOAID,
        x.user_id,
        x.display_name,
        x.user_gender,
        x.user_id_by_app,
        x.avatar,
        x.PhoneNo,
        x.CustomerCodeSys,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectVerifyOtp(ContractVerifyOtp x) => new
    {
        x.Id,
        x.OtpID,
        otpMasked = string.IsNullOrEmpty(x.OtpCode) ? "" : "******",
        x.ContractCode,
        x.UserCodeSign,
        x.PartyCode,
        x.ChannelType,
        x.Recipient,
        x.QRCodePayload,
        x.CreatedDate,
        x.EndDate,
        x.FlagActive,
        x.VerifiedAt,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectSigningVm(CustomerSigningVm vm) => new
    {
        status = vm.Status.ToString(),
        vm.NetworkID,
        vm.OrgID,
        vm.MST,
        vm.ContractTitle,
        vm.ContractNo,
        vm.ContractCode,
        vm.FileUrl,
        vm.IsOrgCreate,
        vm.UserCodeSysSign,
        vm.UserNameSign,
        vm.UserEmailSign,
        vm.UserPhoneSign,
        vm.PartyCode,
        vm.CheckOTP,
        elements = vm.ContractElementList.Select(e => new
        {
            e.ElementId,
            e.PartyCode,
            e.ElementType,
            e.PageIdx,
            e.ElementSignStatus,
            e.TimeOfSigning,
            e.ConfirmBy
        })
    };
}

public record BindZaloRequest(string ZaloUserID, string? Actor = null);
public record VerifyOtpRequest(string ContractCode, string? UserCodeSign, string OtpCode, string? Actor = null);
