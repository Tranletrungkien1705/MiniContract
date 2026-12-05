using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý Mẫu hợp đồng (port 1:1 Contract_TempContract/Index, Update, Detail — Contract_TempContract).
/// </summary>
public class TempContractController(
    ITempContractService svc,
    IContractService contractSvc,
    IOrgBranchService branchSvc,
    ICustomerService custSvc,
    IUserService userSvc) : Controller
{
    [HttpGet("/TempContract")]
    [HttpGet("/TempContract/Index")]
    [HttpGet("/Contract_TempContract")]
    [HttpGet("/Contract_TempContract/Index")]
    public async Task<IActionResult> Index(
        string? contractName,
        string? contractType,
        string? orgCode,
        string? flagActive,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 0,
        int pageSize = 15)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new TempContractSearchFilter
        {
            ContractName = contractName,
            ContractType = contractType,
            OrgCode = orgCode,
            FlagActive = active,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.Types = await contractSvc.TypesAsync();
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        return View("Index", await svc.SearchAsync(filter));
    }

    // port 1:1 Contract_TempContract/BindDataContract_TempContract.cshtml
    [HttpGet("/TempContract/BindDataContract_TempContract")]
    [HttpGet("/Contract_TempContract/BindDataContract_TempContract")]
    public async Task<IActionResult> BindDataContract_TempContract(
        string? contractName,
        string? contractType,
        string? orgCode,
        string? flagActive,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 0,
        int pageSize = 15,
        bool partial = false)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new TempContractSearchFilter
        {
            ContractName = contractName,
            ContractType = contractType,
            OrgCode = orgCode,
            FlagActive = active,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.Types = await contractSvc.TypesAsync();
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        ViewBag.IsPartial = partial;
        var res = await svc.SearchAsync(filter);
        return partial ? PartialView("BindDataContract_TempContract", res) : View("BindDataContract_TempContract", res);
    }

    [HttpGet("/TempContract/Create")]
    [HttpGet("/Contract_TempContract/Create")]
    public async Task<IActionResult> Create(string? copy)
    {
        await LoadFormLookupsAsync();
        var input = new TempContractUpsertInput { FlagActive = true, FlagIsFilePath = true };
        if (!string.IsNullOrWhiteSpace(copy))
        {
            var src = await svc.GetByCodeAsync(copy);
            if (src != null)
            {
                input = MapFromEntity(src);
                input.TContractCode = null;
                input.TContracName = $"{src.TContracName} (Bản sao)";
            }
        }
        ViewBag.TempId = 0;
        ViewBag.IsUpdate = false;
        return View("Update", input);
    }

    [HttpGet("/TempContract/Update/{id:int}")]
    [HttpGet("/Contract_TempContract/Update/{id:int}")]
    public async Task<IActionResult> Update(int id)
    {
        var entity = await svc.GetAsync(id);
        if (entity == null) return NotFound();
        await LoadFormLookupsAsync();
        ViewBag.TempId = entity.Id;
        ViewBag.IsUpdate = true;
        return View("Update", MapFromEntity(entity));
    }

    [HttpPost("/TempContract/Save")]
    [HttpPost("/Contract_TempContract/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, TempContractUpsertInput input, string act = "save")
    {
        input.Actor = "web";
        input.Parties ??= [];
        input.Users ??= [];
        input.Elements ??= [];
        input.Files ??= [];

        var (ok, msg, data) = await svc.SaveAsync(id > 0 ? id : null, input, act);
        if (!ok)
        {
            TempData["Error"] = msg;
            await LoadFormLookupsAsync();
            ViewBag.TempId = id;
            ViewBag.IsUpdate = id > 0;
            return View("Update", input);
        }

        TempData["Success"] = msg;
        if (string.Equals(act, "new", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction(nameof(Create));
        if (string.Equals(act, "copy", StringComparison.OrdinalIgnoreCase) && data != null)
            return RedirectToAction(nameof(Update), new { id = data.Id });
        return RedirectToAction(nameof(Detail), new { id = data!.Id });
    }

    [HttpGet("/TempContract/Detail/{id:int}")]
    [HttpGet("/Contract_TempContract/Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var entity = await svc.GetAsync(id);
        if (entity == null) return NotFound();
        ViewBag.Types = await contractSvc.TypesAsync();
        return View("Detail", entity);
    }

    [HttpPost("/TempContract/UseForContract/{id:int}")]
    [HttpPost("/Contract_TempContract/UseForContract/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UseForContract(int id)
    {
        var (ok, msg, contract) = await svc.UseForContractAsync(id, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        if (ok && contract != null)
            return RedirectToAction("Detail", "Contract", new { id = contract.Id });
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost("/TempContract/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteAsync(ids ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/TempContract/StopTemplates")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopTemplates(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/TempContract/ActiveTemplates")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveTemplates(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/TempContract/Export")]
    public async Task<IActionResult> Export(
        string? contractName,
        string? contractType,
        string? orgCode,
        string? flagActive,
        DateTime? fromDate,
        DateTime? toDate)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var bytes = await svc.ExportCsvAsync(new TempContractSearchFilter
        {
            ContractName = contractName,
            ContractType = contractType,
            OrgCode = orgCode,
            FlagActive = active,
            FromDate = fromDate,
            ToDate = toDate
        });
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachMauHopDong-{DateTime.Now:yyyyMMdd}.csv");
    }

    private async Task LoadFormLookupsAsync()
    {
        ViewBag.Types = await contractSvc.TypesAsync();
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        ViewBag.Customers = (await custSvc.SearchAsync(new CustomerSearchFilter { PageSize = 100 })).Items;
        ViewBag.Users = (await userSvc.SearchAsync(new UserSearchFilter { PageSize = 100 })).Items;
    }

    private static TempContractUpsertInput MapFromEntity(Models.TempContract e) => new()
    {
        TContractCode = e.TContractCode,
        NetworkID = e.NetworkID,
        OrgCode = e.OrgCode,
        ContractType = e.ContractType,
        TypeId = e.TypeId,
        TContracName = e.TContracName,
        ContractName = e.ContractName,
        TContractBody = e.TContractBody,
        TContractFileName = e.TContractFileName,
        TContractFilePath = e.TContractFilePath,
        TContractFileVersion = e.TContractFileVersion,
        FlagIsFilePath = e.FlagIsFilePath,
        FlagCreatePartnerSignFirst = e.FlagCreatePartnerSignFirst,
        FlagCheckOrderSign = e.FlagCheckOrderSign,
        FlagSysGenAccessKey = e.FlagSysGenAccessKey,
        Remark = e.Remark,
        FlagActive = e.FlagActive,
        Parties = e.Parties.Select(p => new TempContractPartyInput
        {
            PartyCode = p.PartyCode, CustomerCodeSys = p.CustomerCodeSys, CustomerCode = p.CustomerCode,
            CustomerName = p.CustomerName, MST = p.MST, CustomerAddress = p.CustomerAddress,
            CustomerEmail = p.CustomerEmail, CustomerPhoneNo = p.CustomerPhoneNo, CustomerWebsite = p.CustomerWebsite,
            BankAccountNo = p.BankAccountNo, BankCode = p.BankCode, BankName = p.BankName,
            RepresentName = p.RepresentName, RepresentPosition = p.RepresentPosition, Description = p.Description,
            FlagActive = p.FlagActive
        }).ToList(),
        Users = e.Users.Select(u => new TempContractUserInput
        {
            PartyCode = u.PartyCode, Idx = u.Idx, UserCodeSysSign = u.UserCodeSysSign, UserCodeSign = u.UserCodeSign,
            UserNameSign = u.UserNameSign, UserEmail = u.UserEmail, UserPhone = u.UserPhone, UserZalo = u.UserZalo,
            AccessKey = u.AccessKey, SignDetailJson = u.SignDetailJson, FlagActive = u.FlagActive
        }).ToList(),
        Elements = e.Elements.Select(el => new TempContractElementInput
        {
            ElementId = el.ElementId, SignByCode = el.SignByCode, DataType = el.DataType, ElementType = el.ElementType,
            ParamContractCode = el.ParamContractCode, ElementCode = el.ElementCode, ElementName = el.ElementName,
            ElementDes = el.ElementDes, ElementTypeValue = el.ElementTypeValue, PageIdx = el.PageIdx,
            ElementX = el.ElementX, ElementY = el.ElementY, ElementWidth = el.ElementWidth, ElementHeight = el.ElementHeight,
            PageWidth = el.PageWidth, PageHeight = el.PageHeight, ElementImageName = el.ElementImageName,
            FlagIsFilePath = el.FlagIsFilePath, SignTypeCTS = el.SignTypeCTS, FlagActive = el.FlagActive
        }).ToList(),
        Files = e.Files.Select(f => new TempContractFileInput
        {
            Idx = f.Idx, ContractFileName = f.ContractFileName, ContractFilePath = f.ContractFilePath,
            ContractFileDesc = f.ContractFileDesc, RefDocType = f.RefDocType, FlagPublic = f.FlagPublic, FlagActive = f.FlagActive
        }).ToList()
    };
}
