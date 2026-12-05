using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Điều phối ký số đối tác từ xa (port 1:1 ESignController.cs — RemoteSigning.cshtml &amp; Success.cshtml).
/// </summary>
public class ESignController(IContractService svc) : Controller
{
    // 11. port 1:1 ESign/RemoteSigning.cshtml
    [HttpGet("/ESign/RemoteSigning/{id:int?}")]
    [HttpGet("/ESign")]
    [HttpGet("/ESign/Index")]
    public async Task<IActionResult> RemoteSigning(int? id, string? contractCode, string? userToken)
    {
        var all = await svc.ListAsync(null, null);
        var (contract, party, remoteCfg, errCode, errMsg) = await svc.GetRemoteSigningViewAsync(id, contractCode, userToken);
        ViewBag.AllContracts = all;
        ViewBag.TargetParty = party;
        ViewBag.RemoteConfig = remoteCfg;
        ViewBag.ErrorCode = errCode;
        ViewBag.ErrorMessage = errMsg;
        return View("RemoteSigning", contract);
    }

    [HttpPost("/ESign/PartySign")]
    [HttpPost("/ESign/RemoteSigning")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PartySign(PartyRemoteSignInput input)
    {
        var res = await svc.PartyRemoteSignAsync(input);
        if (!res.Ok)
        {
            TempData["Error"] = $"{res.Message} ({res.ErrorCode})";
            return RedirectToAction(nameof(RemoteSigning), new
            {
                id = res.ContractId ?? input.ContractId,
                contractCode = res.ContractCode ?? input.ContractCode,
                userToken = input.UserToken
            });
        }
        return RedirectToAction(nameof(Success), new
        {
            message = "success",
            contractId = res.ContractId,
            contractCode = res.ContractCode,
            partyName = res.PartyName,
            urlFile = res.FileUrl
        });
    }

    [HttpPost("/ESign/SendOTP")]
    [ValidateAntiForgeryToken]
    public IActionResult SendOTP(int contractId, int partyId, string? contractCode, string? userToken)
    {
        var code = svc.OtpGenerate(partyId);
        TempData["Success"] = $"Mã OTP ký từ xa (demo): {code} — có hiệu lực trong 5 phút.";
        return RedirectToAction(nameof(RemoteSigning), new { id = contractId, contractCode, userToken });
    }

    // 12. port 1:1 ESign/Success.cshtml
    [HttpGet("/ESign/Success")]
    [HttpGet("/ESign/ReturnResultPage")]
    public async Task<IActionResult> Success(
        string? message = "success",
        int? contractId = null,
        string? contractCode = null,
        string? partyName = null,
        string? urlFile = null)
    {
        Contract? c = null;
        if (contractId.HasValue && contractId.Value > 0)
            c = await svc.GetAsync(contractId.Value);
        else if (!string.IsNullOrWhiteSpace(contractCode))
        {
            var all = await svc.ListAsync(null, null);
            c = all.FirstOrDefault(x => x.Code == contractCode.Trim());
        }

        var isOk = string.IsNullOrWhiteSpace(message) || string.Equals(message, "success", StringComparison.OrdinalIgnoreCase);
        if (isOk)
        {
            ViewBag.MessageText = "Tài liệu đã được ký thành công";
            ViewBag.SubMessageText = "Bạn sẽ nhận được bản sao cuối cùng của tài liệu";
            var dbFallback = IsSafeLocalFileUrl(c?.ContractFilePath, out var dbSafe)
                ? dbSafe
                : (c != null ? $"/Contract/Pdf/{c.Id}" : "/Contract");
            ViewBag.UrlFile = IsSafeLocalFileUrl(urlFile, out var safeUrl)
                ? safeUrl
                : dbFallback;
        }
        else if (string.Equals(message, "error-signer-not-valid", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.MessageText = "Không tìm thấy thông tin đối tác ký";
            ViewBag.SubMessageText = "ErridQContract.Contract_Contract_PartySignX_Invalid_UserToken";
            ViewBag.UrlFile = "/ESign/RemoteSigning";
        }
        else
        {
            ViewBag.MessageText = "Phiên ký đã hết hạn";
            ViewBag.SubMessageText = "";
            ViewBag.UrlFile = "/ESign/RemoteSigning";
        }

        ViewBag.IsSuccess = isOk;
        ViewBag.PartyName = partyName ?? "";
        return View("Success", c);
    }

    private bool IsSafeLocalFileUrl(string? raw, out string safe)
    {
        safe = "";
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var norm = raw.Trim().Replace("\\", "/");
        if (!norm.StartsWith('/') || norm.StartsWith("//")) return false;
        if (Url != null && !Url.IsLocalUrl(norm)) return false;
        safe = norm;
        return true;
    }
}
