using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniContract.Controllers;

public class ContractController(IContractService svc, ICustomerService customerSvc, ITempContractService tempSvc) : Controller
{
    [HttpGet("/Contract")]
    [HttpGet("/Contract/Index")]
    [HttpGet("/Contract_Contract")]
    [HttpGet("/Contract_Contract/Index")]
    public async Task<IActionResult> Index(
        ContractStatus? status,
        string? q,
        string? contractNo,
        string? contractCode,
        string? signBy,
        int? typeId,
        string? sendStatus,
        DateTime? fromDate,
        DateTime? toDate,
        bool needToSign = false,
        int page = 0,
        int pageSize = 15)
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
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Status = status;
        ViewBag.Q = q;
        ViewBag.Filter = filter;
        ViewBag.Types = await svc.TypesAsync();
        return View("Index", await svc.SearchContractsPagedAsync(filter));
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        ContractStatus? status,
        string? q,
        string? contractNo,
        string? contractCode,
        string? signBy,
        int? typeId,
        string? sendStatus,
        DateTime? fromDate,
        DateTime? toDate,
        bool needToSign = false)
    {
        var bytes = await svc.ExportContractsCsvAsync(new ContractSearchFilter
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
            NeedToSign = needToSign
        });
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachHopDong-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelMulti(List<int> ids)
    {
        var (ok, msg, _) = await svc.CancelMultiAsync(ids ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMulti(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteMultiDraftsAsync(ids ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    // ── Wave 4: port 1:1 Contract_Contract/Create.cshtml ──────────────
    [HttpGet("/Contract/Create")]
    [HttpGet("/Contract_Contract/Create")]
    public async Task<IActionResult> Create(int? copy)
    {
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.Customers = (await customerSvc.SearchAsync(new CustomerSearchFilter { PageSize = 100 })).Items;
        ViewBag.RefContracts = await svc.SearchContractRefNoAsync(null, null, null);
        if (copy.HasValue)
        {
            var src = await svc.GetAsync(copy.Value);
            if (src != null) ViewBag.CopyFrom = src;
        }
        return View("Create");
    }

    [HttpPost("/Contract/Create")]
    [HttpPost("/Contract_Contract/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractUpsertFullInput input, string[]? channelContract, string[]? channelOtp)
    {
        if (channelContract is { Length: > 0 })
            input.ChannelTypeContract = string.Join(",", channelContract);
        if (channelOtp is { Length: > 0 })
            input.ChannelTypeOTP = string.Join(",", channelOtp);
        input.CreatedBy = "web";

        var (ok, msg, data) = await svc.CreateFullAsync(input);
        if (!ok || data == null)
        {
            TempData["Error"] = msg;
            ViewBag.Types = await svc.TypesAsync();
            ViewBag.Customers = (await customerSvc.SearchAsync(new CustomerSearchFilter { PageSize = 100 })).Items;
            ViewBag.RefContracts = await svc.SearchContractRefNoAsync(null, null, null);
            ViewBag.PrevInput = input;
            return View("Create");
        }
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Detail), new { id = data.Id });
    }

    // ── Wave 4: port 1:1 Contract_Contract/Update.cshtml ──────────────
    [HttpGet("/Contract/Update/{id:int}")]
    [HttpGet("/Contract_Contract/Update/{id:int}")]
    public async Task<IActionResult> Update(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound();
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.Customers = (await customerSvc.SearchAsync(new CustomerSearchFilter { PageSize = 100 })).Items;
        ViewBag.RefContracts = await svc.SearchContractRefNoAsync(null, null, null);
        return View("Update", c);
    }

    [HttpPost("/Contract/Update/{id:int}")]
    [HttpPost("/Contract_Contract/Update/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, ContractUpsertFullInput input, string[]? channelContract, string[]? channelOtp)
    {
        if (channelContract is { Length: > 0 })
            input.ChannelTypeContract = string.Join(",", channelContract);
        if (channelOtp is { Length: > 0 })
            input.ChannelTypeOTP = string.Join(",", channelOtp);
        input.CreatedBy = "web";

        var (ok, msg, _) = await svc.UpdateFullAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok) return RedirectToAction(nameof(Update), new { id });
        return RedirectToAction(nameof(Detail), new { id });
    }

    // ── Wave 4: port 1:1 Contract_Contract/Detail.cshtml ──────────────
    [HttpGet("/Contract/Detail/{id:int}")]
    [HttpGet("/Contract_Contract/Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound();
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.SendHists = await svc.GetSendHistAsync(id);
        ViewBag.ModalData = await svc.GetModalDataAsync(id);
        return View("Detail", c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDetailRemark(int id, string? remark)
    {
        var (ok, msg) = await svc.UpdateRemarkAsync(id, remark);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
    }

    // ── Wave 4: port 1:1 Contract_Contract/Sign.cshtml ────────────────
    [HttpGet("/Contract/Sign/{id:int}")]
    [HttpGet("/Contract_Contract/Sign/{id:int}")]
    public async Task<IActionResult> Sign(int id, int? partyId, bool send = false)
    {
        var state = await svc.GetSigningViewStateAsync(id, partyId);
        if (state == null) return NotFound();
        ViewBag.Send = send;
        return View("Sign", state);
    }

    [HttpPost("/Contract/Sign/{id:int}")]
    [HttpPost("/Contract_Contract/Sign/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sign(int id, SignInfoInput input)
    {
        var (ok, msg) = await svc.SignInfoAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return ok
            ? RedirectToAction(nameof(Detail), new { id })
            : RedirectToAction(nameof(Sign), new { id, partyId = input.PartyId, send = input.SendAfterSign });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult SignOtpGenerate(int id, int partyId, bool send = false)
    {
        var code = svc.OtpGenerate(partyId);
        TempData["Success"] = $"Mã OTP (demo): {code} — nhập để xác nhận ký (hết hạn 5 phút).";
        return RedirectToAction(nameof(Sign), new { id, partyId, send });
    }

    // ── Màn 1: port 1:1 Contract_Contract_Info_Detail.cshtml ─────────
    public async Task<IActionResult> InfoDetail(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound();
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.SendHists = await svc.GetSendHistAsync(id);
        ViewBag.ModalData = await svc.GetModalDataAsync(id);
        return View(c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInfoDetail(int id, ContractInfoUpdateInput input,
        string[]? channelContract, string[]? channelOtp)
    {
        if (channelContract is { Length: > 0 })
            input.ChannelTypeContract = string.Join(",", channelContract);
        if (channelOtp is { Length: > 0 })
            input.ChannelTypeOTP = string.Join(",", channelOtp);

        var (ok, msg) = await svc.UpdateInfoDetailAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InfoDetail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRemark(int id, string? remark)
    {
        var (ok, msg) = await svc.UpdateRemarkAsync(id, remark);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InfoDetail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyContract(int id)
    {
        var (ok, msg, newId) = await svc.CopyContractAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return ok && newId.HasValue ? RedirectToAction(nameof(InfoDetail), new { id = newId.Value }) : RedirectToAction(nameof(InfoDetail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContract(int id)
    {
        var (ok, msg) = await svc.DeleteContractAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return ok ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(InfoDetail), new { id });
    }

    // ── Màn 4 Wave 2: port 1:1 Contract_Contract/Modal.cshtml ────────
    [HttpGet]
    public async Task<IActionResult> Modal(int? id)
    {
        var vm = await svc.GetModalDataAsync(id);
        return View("Modal", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUserAccess(int contractId, List<UserInContractInput> users)
    {
        var (ok, msg, _) = await svc.SaveUserInContractAsync(contractId, users ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveChecker(int contractId, CheckerInput input)
    {
        var (ok, msg, _) = await svc.AddOrUpdateCheckerAsync(contractId, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChecker(int contractId, int checkerId)
    {
        var (ok, msg) = await svc.RemoveCheckerAsync(contractId, checkerId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAttr(int contractId, ContractAttrEditInput input)
    {
        var (ok, msg, _) = await svc.UpdateAttributeElementAsync(contractId, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> FinishContract(int contractId, FinishContractInput input, string? returnTo)
    {
        var (ok, msg) = await svc.FinishContractAsync(contractId, input);
        TempData[ok ? "Success" : "Error"] = msg;
        if (string.Equals(returnTo, "InfoDetail", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction(nameof(InfoDetail), new { id = contractId });
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resend(int contractId, List<ResendItemInput> items)
    {
        var (ok, msg, _) = await svc.ResendContractAsync(contractId, items ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateContractType(int? contractId, ContractTypeInput input)
    {
        var (ok, msg, _) = await svc.CreateContractTypeAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateContractType(int? contractId, int typeId, ContractTypeInput input)
    {
        var (ok, msg, _) = await svc.UpdateContractTypeAsync(typeId, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePartyZalo(int contractId, int partyId, string zaloUserId)
    {
        var (ok, msg) = await svc.UpdatePartyZaloAsync(contractId, partyId, zaloUserId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Modal), new { id = contractId });
    }

    // ── Màn 2: port 1:1 SignMulti.cshtml ─────────────────────────────
    public async Task<IActionResult> SignMulti(string? q, ContractStatus? status)
    {
        ViewBag.Q = q;
        ViewBag.Status = status;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        var list = await svc.ListForSignMultiAsync(q, status);
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SignMulti(SignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 hợp đồng để ký.";
            return RedirectToAction(nameof(SignMulti));
        }
        var result = await svc.SignMultiAsync(input);
        ViewBag.Result = result;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        if (result.FailedCount == 0)
            TempData["Success"] = $"Đã ký thành công {result.SignedCount}/{result.Total} HĐ/TL (lô {result.BatchGuid[..Math.Min(8, result.BatchGuid.Length)]}).";
        else
            TempData["Error"] = $"Ký thành công {result.SignedCount}/{result.Total}, lỗi {result.FailedCount} HĐ/TL.";

        var list = await svc.ListForSignMultiAsync(null, null);
        return View(list);
    }

    // ── Màn 3: port 1:1 CreateMulti.cshtml ───────────────────────────
    public async Task<IActionResult> CreateMulti()
    {
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMulti(CreateMultiInput input,
        string[]? channelContract, string[]? channelOtp)
    {
        if (channelContract is { Length: > 0 })
            input.ChannelTypeContract = string.Join(",", channelContract);
        if (channelOtp is { Length: > 0 })
            input.ChannelTypeOTP = string.Join(",", channelOtp);
        input.CreatedBy = "web";

        var result = await svc.CreateMultiAsync(input);
        if (!result.Ok)
        {
            TempData["Error"] = result.Message;
            ViewBag.Types = await svc.TypesAsync();
            ViewBag.BatchGuid = result.BatchGuid;
            ViewBag.PrevInput = input;
            return View();
        }

        TempData["Success"] = $"{result.Message} Số HĐ: {string.Join(", ", result.CreatedNumbers)}";
        return RedirectToAction(nameof(Index));
    }

    // ── Màn 4: port 1:1 Contract_Contract_Info_Sign.cshtml ───────────
    public async Task<IActionResult> InfoSign(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound();
        return View(c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> InfoSign(int id, SignInfoInput input)
    {
        var (ok, msg) = await svc.SignInfoAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InfoSign), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult InfoSignOtp(int id, int partyId)
    {
        var code = svc.OtpGenerate(partyId);
        TempData["Success"] = $"Mã OTP (demo): {code} — nhập để ký vị trí (hết hạn 5 phút).";
        return RedirectToAction(nameof(InfoSign), new { id });
    }

    // ── Các action cũ giữ nguyên ─────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id)
    {
        try { await svc.SendAsync(id); TempData["Success"] = "Đã gửi hợp đồng cho các bên ký."; }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try { await svc.CancelAsync(id); TempData["Success"] = "Đã hủy hợp đồng."; }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SignCks(int id, int partyId)
    {
        var (ok, msg) = await svc.SignCksAsync(id, partyId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult OtpGenerate(int id, int partyId)
    {
        var code = svc.OtpGenerate(partyId);
        TempData["Success"] = $"Mã OTP (demo): {code} — nhập để ký (hết hạn 5 phút).";
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SignOtp(int id, int partyId, string otp)
    {
        var (ok, msg) = await svc.SignOtpAsync(id, partyId, otp);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
    }

    // Bản thể hiện PDF của hợp đồng (kèm trạng thái ký các bên)
    public async Task<IActionResult> Pdf(int id)
    {
        var c = await svc.GetAsync(id);
        if (c == null) return NotFound();
        var (statusText, _) = Ui.Status(c.Status);
        var bytes = Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(t => t.FontSize(11).FontFamily("Arial"));
                page.Header().Column(col =>
                {
                    col.Item().Text("HỢP ĐỒNG").FontSize(20).Bold().AlignCenter();
                    col.Item().Text(c.Title).FontSize(13).AlignCenter();
                    col.Item().Text($"Số: {c.DisplayNo} (Mã: {c.Code}) — Trạng thái: {statusText}").FontSize(9).AlignCenter().FontColor(Colors.Grey.Darken1);
                });
                page.Content().PaddingVertical(15).Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Text($"Giá trị: {c.Value:N0} {c.CurrencyCode} (Quy đổi: {c.ValExchange:N0} VND)");
                    col.Item().Text("Nội dung:").Bold();
                    col.Item().Text(c.Body);
                    col.Item().PaddingTop(10).Text("Các bên & chữ ký:").Bold();
                    foreach (var p in c.Parties.OrderBy(x => x.SignOrder))
                    {
                        var sig = c.Signatures.FirstOrDefault(s => s.PartyId == p.Id);
                        var line = $"• {Ui.Role(p.Role)}: {p.Name}" +
                                   (p.HasSigned ? $"  ✔ đã ký ({(sig != null ? Ui.Method(sig.Method) : "")}) lúc {p.SignedAt:dd/MM/yyyy HH:mm}" : "  ☐ chưa ký");
                        col.Item().Text(line);
                    }
                });
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("MiniContract — bản thể hiện điện tử. ").FontSize(8).FontColor(Colors.Grey.Medium);
                    t.Span($"Xuất lúc {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf();
        return File(bytes, "application/pdf", $"HopDong-{c.Code}.pdf");
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 6 — 12 MÀN CONTRACT_CONTRACT/*
    // ═════════════════════════════════════════════════════════════════

    // 1. port 1:1 Contract_Contract/BindDataMst_Customer.cshtml
    [HttpGet("/Contract/BindDataMst_Customer")]
    [HttpGet("/Contract_Contract/BindDataMst_Customer")]
    public async Task<IActionResult> BindDataMst_Customer(
        string? q, string? customerType, string? customerGrpCode,
        string ctlevel = "2", string partycode = "",
        int page = 0, int pageSize = 10, bool partial = false)
    {
        var paged = await customerSvc.PopupSearchAsync(new CustomerPopupSearchFilter
        {
            Keyword = q,
            CustomerTypes = customerType,
            CustomerGrpCodes = customerGrpCode,
            Page = page,
            PageSize = pageSize
        });
        ViewBag.Q = q;
        ViewBag.CustomerType = customerType;
        ViewBag.CustomerGrpCode = customerGrpCode;
        ViewBag.CtLevel = ctlevel;
        ViewBag.PartyCode = partycode;
        ViewBag.IsPartial = partial;
        return partial ? PartialView("BindDataMst_Customer", paged) : View("BindDataMst_Customer", paged);
    }

    // 2. port 1:1 Contract_Contract/BindDataMst_CustomerSearch.cshtml
    [HttpGet("/Contract/BindDataMst_CustomerSearch")]
    [HttpGet("/Contract_Contract/BindDataMst_CustomerSearch")]
    public async Task<IActionResult> BindDataMst_CustomerSearch(
        string? mst, string? name, string? phone, string? email, bool partial = false)
    {
        var list = await customerSvc.QuickSearchAsync(mst, name, phone, email);
        ViewBag.Mst = mst;
        ViewBag.Name = name;
        ViewBag.Phone = phone;
        ViewBag.Email = email;
        ViewBag.IsPartial = partial;
        return partial ? PartialView("BindDataMst_CustomerSearch", list) : View("BindDataMst_CustomerSearch", list);
    }

    // 3. port 1:1 Contract_Contract/ShowPopupMst_Customer.cshtml
    [HttpGet("/Contract/ShowPopupMst_Customer")]
    [HttpGet("/Contract_Contract/ShowPopupMst_Customer")]
    public async Task<IActionResult> ShowPopupMst_Customer(
        string? q, string? customerType, string? customerGrpCode,
        string ctlevel = "2", string partycode = "",
        int page = 0, int pageSize = 10)
    {
        var lookups = await customerSvc.GetLookupsAsync();
        var paged = await customerSvc.PopupSearchAsync(new CustomerPopupSearchFilter
        {
            Keyword = q,
            CustomerTypes = customerType,
            CustomerGrpCodes = customerGrpCode,
            Page = page,
            PageSize = pageSize
        });
        ViewBag.Lookups = lookups;
        ViewBag.Q = q;
        ViewBag.CustomerType = customerType;
        ViewBag.CustomerGrpCode = customerGrpCode;
        ViewBag.CtLevel = ctlevel;
        ViewBag.PartyCode = partycode;
        return View("ShowPopupMst_Customer", paged);
    }

    // 4. port 1:1 Contract_Contract/ShowPopup_Contract_SendHist.cshtml
    [HttpGet("/Contract/ShowPopup_Contract_SendHist/{id:int?}")]
    [HttpGet("/Contract_Contract/ShowPopup_Contract_SendHist/{id:int?}")]
    public async Task<IActionResult> ShowPopup_Contract_SendHist(int? id, string? bulletinType, bool canSend = true)
    {
        var all = await svc.ListAsync(null, null);
        var targetId = id ?? all.FirstOrDefault()?.Id ?? 0;
        var (contract, items) = await svc.GetSendHistPopupAsync(targetId, bulletinType, canSend);
        ViewBag.AllContracts = all;
        ViewBag.ContractData = contract;
        ViewBag.BulletinType = bulletinType ?? "";
        ViewBag.CanSend = !string.Equals(bulletinType, "OTP", StringComparison.OrdinalIgnoreCase) && canSend;
        return View("ShowPopup_Contract_SendHist", items);
    }

    [HttpPost("/Contract/ReSendHist/{id:int}")]
    [HttpPost("/Contract_Contract/ContractReSendHist/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReSendHist(int id, List<ResendItemInput> items, string? bulletinType)
    {
        var selected = (items ?? []).Where(x => !string.IsNullOrWhiteSpace(x.InfoReceive) && !string.IsNullOrWhiteSpace(x.UserToken)).ToList();
        var (ok, msg, _) = await svc.ResendContractAsync(id, selected);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowPopup_Contract_SendHist), new { id, bulletinType, canSend = true });
    }

    // 5. port 1:1 Contract_Contract/Contract_Contract_Info.cshtml
    [HttpGet("/Contract/Contract_Contract_Info/{id:int?}")]
    [HttpGet("/Contract_Contract/Contract_Contract_Info/{id:int?}")]
    public async Task<IActionResult> Contract_Contract_Info(int? id)
    {
        var all = await svc.ListAsync(null, null);
        Contract? model = null;
        if (id.HasValue && id.Value > 0)
            model = await svc.GetAsync(id.Value);
        else if (all.Count > 0)
            model = await svc.GetAsync(all[0].Id);

        ViewBag.Types = await svc.TypesAsync();
        ViewBag.TempContracts = (await tempSvc.SearchAsync(new TempContractSearchFilter { FlagActive = true, PageSize = 50 })).Items;
        ViewBag.RefContracts = await svc.SearchContractRefNoAsync(null, null, null);
        ViewBag.ParamElements = await svc.GetParamContractElementsAsync();
        ViewBag.AllContracts = all;
        ViewBag.ViewType = model == null ? "create" : (model.Status == ContractStatus.Draft ? "update" : "detail");
        return View("Contract_Contract_Info", model ?? new Contract { FlagOrgCreate = true, ContractDate = DateTime.Now.Date, ChannelTypeContract = "EMAIL", ChannelTypeOTP = "EMAIL" });
    }

    [HttpPost("/Contract/Contract_Contract_Info")]
    [HttpPost("/Contract_Contract/Contract_Contract_Info")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveContractInfo(int? id, ContractUpsertFullInput input, string[]? channelContract, string[]? channelOtp)
    {
        if (channelContract is { Length: > 0 })
            input.ChannelTypeContract = string.Join(",", channelContract);
        if (channelOtp is { Length: > 0 })
            input.ChannelTypeOTP = string.Join(",", channelOtp);
        input.CreatedBy = "web";

        if (id.HasValue && id.Value > 0)
        {
            var (ok, msg, data) = await svc.UpdateFullAsync(id.Value, input);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Contract_Contract_Info), new { id = data?.Id ?? id.Value });
        }
        else
        {
            var (ok, msg, data) = await svc.CreateFullAsync(input);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Contract_Contract_Info), new { id = data?.Id });
        }
    }

    // 6. port 1:1 Contract_Contract/ESign.cshtml
    [HttpGet("/Contract/ESign/{id:int?}")]
    [HttpGet("/Contract_Contract/ESign/{id:int?}")]
    public async Task<IActionResult> ESign(int? id)
    {
        var all = await svc.ListAsync(null, null);
        var targetId = id ?? all.FirstOrDefault(x => x.Status is ContractStatus.Draft or ContractStatus.Sent or ContractStatus.PartiallySigned)?.Id
            ?? all.FirstOrDefault()?.Id ?? 0;
        var c = targetId > 0 ? await svc.GetAsync(targetId) : null;
        if (c == null) return NotFound();
        ViewBag.AllContracts = all;
        ViewBag.FinishReasons = (await svc.GetModalDataAsync(c.Id)).FinishReasons;
        return View("ESign", c);
    }

    [HttpPost("/Contract/ESign/{id:int}")]
    [HttpPost("/Contract_Contract/ESign/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ESign(int id, ESignRequestInput input)
    {
        var (ok, msg, _, _) = await svc.ApprovedAndSignAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ESign), new { id });
    }

    // 7. port 1:1 Contract_Contract/ESign_Multi.cshtml
    [HttpGet("/Contract/ESign_Multi")]
    [HttpGet("/Contract_Contract/ESign_Multi")]
    public async Task<IActionResult> ESign_Multi(string? q, ContractStatus? status)
    {
        ViewBag.Q = q;
        ViewBag.Status = status;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        var list = await svc.ListForSignMultiAsync(q, status);
        return View("ESign_Multi", list);
    }

    [HttpPost("/Contract/ESign_Multi")]
    [HttpPost("/Contract_Contract/ESign_Multi")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ESign_Multi(ESignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 hợp đồng để ký số client.";
            return RedirectToAction(nameof(ESign_Multi));
        }
        var res = await svc.ApprovedSignAndSendMessageBatchAsync(input, isRemote: false);
        ViewBag.BatchResult = res;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        TempData[res.FailedContract == 0 ? "Success" : "Error"] =
            $"Ký USBToken theo lô {res.BatchGuid[..Math.Min(8, res.BatchGuid.Length)]}: thành công {res.SuccessContract}/{res.TotalContract}, lỗi {res.FailedContract}.";
        var list = await svc.ListForSignMultiAsync(null, null);
        return View("ESign_Multi", list);
    }

    // 8. port 1:1 Contract_Contract/ESign_MultiRemote.cshtml
    [HttpGet("/Contract/ESign_MultiRemote")]
    [HttpGet("/Contract_Contract/ESign_MultiRemote")]
    public async Task<IActionResult> ESign_MultiRemote(string? q, ContractStatus? status)
    {
        ViewBag.Q = q;
        ViewBag.Status = status;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        var list = await svc.ListForSignMultiAsync(q, status);
        return View("ESign_MultiRemote", list);
    }

    [HttpPost("/Contract/ESign_MultiRemote")]
    [HttpPost("/Contract_Contract/ESign_MultiRemote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ESign_MultiRemote(ESignMultiInput input)
    {
        if (input.ContractIds == null || input.ContractIds.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 hợp đồng để ký từ xa Remote Signing.";
            return RedirectToAction(nameof(ESign_MultiRemote));
        }
        var res = await svc.ApprovedSignAndSendMessageBatchAsync(input, isRemote: true);
        ViewBag.BatchResult = res;
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        TempData[res.FailedContract == 0 ? "Success" : "Error"] =
            $"Ký Remote Signing theo lô {res.BatchGuid[..Math.Min(8, res.BatchGuid.Length)]}: thành công {res.SuccessContract}/{res.TotalContract}, lỗi {res.FailedContract}.";
        var list = await svc.ListForSignMultiAsync(null, null);
        return View("ESign_MultiRemote", list);
    }

    // 9. port 1:1 Contract_Contract/Scripts_CreateContract.cshtml
    [HttpGet("/Contract/Scripts_CreateContract")]
    [HttpGet("/Contract_Contract/Scripts_CreateContract")]
    public async Task<IActionResult> Scripts_CreateContract()
    {
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        return View("Scripts_CreateContract");
    }

    // 10. port 1:1 Contract_Contract/Scripts_CreateMulti.cshtml
    [HttpGet("/Contract/Scripts_CreateMulti")]
    [HttpGet("/Contract_Contract/Scripts_CreateMulti")]
    public async Task<IActionResult> Scripts_CreateMulti()
    {
        ViewBag.Types = await svc.TypesAsync();
        ViewBag.BatchGuid = Guid.NewGuid().ToString("N");
        return View("Scripts_CreateMulti");
    }

    // 11. port 1:1 Contract_Contract/Scripts_Pdf.cshtml
    [HttpGet("/Contract/Scripts_Pdf/{id:int?}")]
    [HttpGet("/Contract_Contract/Scripts_Pdf/{id:int?}")]
    public async Task<IActionResult> Scripts_Pdf(int? id)
    {
        var all = await svc.ListAsync(null, null);
        var targetId = id ?? all.FirstOrDefault(x => x.Status == ContractStatus.Draft)?.Id ?? all.FirstOrDefault()?.Id ?? 0;
        var c = targetId > 0 ? await svc.GetAsync(targetId) : null;
        if (c == null) return NotFound();
        ViewBag.AllContracts = all;
        ViewBag.ParamElements = await svc.GetParamContractElementsAsync();
        ViewBag.ViewType = c.Status == ContractStatus.Draft ? "update" : "view";
        return View("Scripts_Pdf", c);
    }

    [HttpPost("/Contract/SaveScriptsPdf/{id:int}")]
    [HttpPost("/Contract_Contract/Scripts_Pdf/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveScriptsPdf(int id, List<ContractElementUpsertInput> elements)
    {
        var (ok, msg, _) = await svc.SaveContractElementsAsync(id, elements ?? [], replaceAll: true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts_Pdf), new { id });
    }

    // 12. port 1:1 Contract_Contract/Scripts_Pdf_Detail.cshtml
    [HttpGet("/Contract/Scripts_Pdf_Detail/{id:int?}")]
    [HttpGet("/Contract_Contract/Scripts_Pdf_Detail/{id:int?}")]
    public async Task<IActionResult> Scripts_Pdf_Detail(int? id)
    {
        var all = await svc.ListAsync(null, null);
        var targetId = id ?? all.FirstOrDefault()?.Id ?? 0;
        var c = targetId > 0 ? await svc.GetAsync(targetId) : null;
        if (c == null) return NotFound();
        ViewBag.AllContracts = all;
        ViewBag.ParamElements = await svc.GetParamContractElementsAsync();
        return View("Scripts_Pdf_Detail", c);
    }
}
