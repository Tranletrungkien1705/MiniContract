using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniContract.Controllers;

public class ContractController(IContractService svc, ICustomerService customerSvc) : Controller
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
}
