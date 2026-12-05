using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// 1-3. LoadData (LoadMst_ContractType, LoadMst_District, LoadMst_Ward)
// ═══════════════════════════════════════════════════════════════════════
public class LoadDataWave2Controller(ITurboBWave2Service svc) : Controller
{
    [HttpGet("/LoadData/LoadMst_ContractType")]
    public async Task<IActionResult> LoadMst_ContractType(string? keyword, string? contractType, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.Keyword = keyword ?? "";
        ViewBag.ContractType = contractType ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("~/Views/LoadData/LoadMst_ContractType.cshtml", await svc.SearchContractTypesAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadData/Mst_ContractType_Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateContractType(ContractTypeW2Input input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateContractTypeAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_ContractType));
    }

    [HttpPost("/LoadData/Mst_ContractType_Update"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateContractType(string contractType, ContractTypeW2PatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateContractTypeAsync(contractType, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_ContractType));
    }

    [HttpPost("/LoadData/Mst_ContractType_Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContractType(string contractType)
    {
        var (ok, msg) = await svc.DeleteContractTypeAsync(contractType);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_ContractType));
    }

    [HttpGet("/LoadData/LoadMst_District")]
    public async Task<IActionResult> LoadMst_District(string? provincecode, string? districtCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.ProvinceCode = provincecode ?? "";
        ViewBag.DistrictCode = districtCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Provinces = (await svc.SearchProvincesAsync(null, true, 0, 100)).Items;
        return View("~/Views/LoadData/LoadMst_District.cshtml", await svc.SearchDistrictsAsync(provincecode, keyword, active, page, recordcount));
    }

    [HttpPost("/LoadData/DistrictCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDistrict(DistrictInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateDistrictAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_District), new { provincecode = input.ProvinceCode });
    }

    [HttpPost("/LoadData/DistrictEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDistrict(string districtCode, DistrictPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateDistrictAsync(districtCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_District), new { provincecode = input.ProvinceCode });
    }

    [HttpPost("/LoadData/DistrictDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDistrict(string districtCode)
    {
        var (ok, msg) = await svc.DeleteDistrictAsync(districtCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_District));
    }

    [HttpGet("/LoadData/LoadMst_Ward")]
    public async Task<IActionResult> LoadMst_Ward(string? provincecode, string? districtcode, string? wardCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.ProvinceCode = provincecode ?? "";
        ViewBag.DistrictCode = districtcode ?? "";
        ViewBag.WardCode = wardCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Provinces = (await svc.SearchProvincesAsync(null, true, 0, 100)).Items;
        ViewBag.Districts = (await svc.SearchDistrictsAsync(provincecode, null, true, 0, 100)).Items;
        return View("~/Views/LoadData/LoadMst_Ward.cshtml", await svc.SearchWardsAsync(provincecode, districtcode, keyword, active, page, recordcount));
    }

    [HttpPost("/LoadData/WardCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateWard(WardInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateWardAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Ward), new { provincecode = input.ProvinceCode, districtcode = input.DistrictCode });
    }

    [HttpPost("/LoadData/WardEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditWard(string wardCode, WardPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateWardAsync(wardCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Ward), new { provincecode = input.ProvinceCode, districtcode = input.DistrictCode });
    }

    [HttpPost("/LoadData/WardDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteWard(string wardCode)
    {
        var (ok, msg) = await svc.DeleteWardAsync(wardCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Ward));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 4-9. LoadDataCustomer (Area, Customer, CustomerGroup, CustomerSource, GovIDType, Province)
// ═══════════════════════════════════════════════════════════════════════
public class LoadDataCustomerWave2Controller(ITurboBWave2Service svc) : Controller
{
    [HttpGet("/LoadDataCustomer/LoadMst_Area")]
    public async Task<IActionResult> LoadMst_Area(string? areaCode, string? customerCodeSys, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.AreaCode = areaCode ?? "";
        ViewBag.CustomerCodeSys = customerCodeSys ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.CustomerInAreas = await svc.GetCustomerInAreasAsync(customerCodeSys);
        return View("~/Views/LoadDataCustomer/LoadMst_Area.cshtml", await svc.SearchAreasAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadDataCustomer/AreaCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArea(AreaInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateAreaAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Area));
    }

    [HttpPost("/LoadDataCustomer/AreaEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditArea(string areaCode, AreaPatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateAreaAsync(areaCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Area));
    }

    [HttpPost("/LoadDataCustomer/AreaDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteArea(string areaCode)
    {
        var (ok, msg) = await svc.DeleteAreaAsync(areaCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Area));
    }

    [HttpGet("/LoadDataCustomer/LoadMst_Customer")]
    public async Task<IActionResult> LoadMst_Customer(string? customerCodeSys, string? areaCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.CustomerCodeSys = customerCodeSys ?? "";
        ViewBag.AreaCode = areaCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Areas = (await svc.SearchAreasAsync(null, true, 0, 100)).Items;
        return View("~/Views/LoadDataCustomer/LoadMst_Customer.cshtml", await svc.SearchCustomersLookupAsync(keyword, areaCode, active, page, recordcount));
    }

    [HttpGet("/LoadDataCustomer/LoadMst_CustomerGroup")]
    public async Task<IActionResult> LoadMst_CustomerGroup(string? customerGrpCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.CustomerGrpCode = customerGrpCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("~/Views/LoadDataCustomer/LoadMst_CustomerGroup.cshtml", await svc.SearchCustomerGroupsAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadDataCustomer/CustomerGroupCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCustomerGroup(CustomerGroupW2Input input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateCustomerGroupAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerGroup));
    }

    [HttpPost("/LoadDataCustomer/CustomerGroupEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCustomerGroup(string customerGrpCode, CustomerGroupW2PatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateCustomerGroupAsync(customerGrpCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerGroup));
    }

    [HttpPost("/LoadDataCustomer/CustomerGroupDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomerGroup(string customerGrpCode)
    {
        var (ok, msg) = await svc.DeleteCustomerGroupAsync(customerGrpCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerGroup));
    }

    [HttpGet("/LoadDataCustomer/LoadMst_CustomerSource")]
    public async Task<IActionResult> LoadMst_CustomerSource(string? customerSourceCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.CustomerSourceCode = customerSourceCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("~/Views/LoadDataCustomer/LoadMst_CustomerSource.cshtml", await svc.SearchCustomerSourcesAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadDataCustomer/CustomerSourceCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCustomerSource(CustomerSourceW2Input input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateCustomerSourceAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerSource));
    }

    [HttpPost("/LoadDataCustomer/CustomerSourceEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCustomerSource(string customerSourceCode, CustomerSourceW2PatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateCustomerSourceAsync(customerSourceCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerSource));
    }

    [HttpPost("/LoadDataCustomer/CustomerSourceDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomerSource(string customerSourceCode)
    {
        var (ok, msg) = await svc.DeleteCustomerSourceAsync(customerSourceCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_CustomerSource));
    }

    [HttpGet("/LoadDataCustomer/LoadMst_GovIDType")]
    public async Task<IActionResult> LoadMst_GovIDType(string? govIDType, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.GovIDType = govIDType ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("~/Views/LoadDataCustomer/LoadMst_GovIDType.cshtml", await svc.SearchGovIdTypesAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadDataCustomer/GovIDTypeCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGovIdType(GovIdTypeInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateGovIdTypeAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_GovIDType));
    }

    [HttpPost("/LoadDataCustomer/GovIDTypeEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditGovIdType(string govIDType, GovIdTypePatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateGovIdTypeAsync(govIDType, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_GovIDType));
    }

    [HttpPost("/LoadDataCustomer/GovIDTypeDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGovIdType(string govIDType)
    {
        var (ok, msg) = await svc.DeleteGovIdTypeAsync(govIDType);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_GovIDType));
    }

    [HttpGet("/LoadDataCustomer/LoadMst_Province")]
    public async Task<IActionResult> LoadMst_Province(string? provinceCode, string? keyword, string? flagActive, int page = 0, int recordcount = 20)
    {
        bool? active = flagActive == "1" ? true : flagActive == "0" ? false : null;
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        return View("~/Views/LoadDataCustomer/LoadMst_Province.cshtml", await svc.SearchProvincesAsync(keyword, active, page, recordcount));
    }

    [HttpPost("/LoadDataCustomer/ProvinceCreate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProvince(ProvinceInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateProvinceAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Province));
    }

    [HttpPost("/LoadDataCustomer/ProvinceEdit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProvince(string provinceCode, ProvincePatchInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateProvinceAsync(provinceCode, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Province));
    }

    [HttpPost("/LoadDataCustomer/ProvinceDelete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProvince(string provinceCode)
    {
        var (ok, msg) = await svc.DeleteProvinceAsync(provinceCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_Province));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 10. Sys_Access / ShowDetailData
// ═══════════════════════════════════════════════════════════════════════
public class SysAccessWave2Controller(ITurboBWave2Service svc) : Controller
{
    [HttpGet("/Sys_Access/ShowDetailData")]
    public async Task<IActionResult> ShowDetailData(string? objectcode, string? keyword)
    {
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/SysAccess/ShowDetailData.cshtml", await svc.GetSysAccessDetailDataAsync(objectcode, keyword));
    }

    [HttpPost("/Sys_Access/SaveGroupsForObject"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGroupsForObject(string objectCode, List<string>? groupCodes, List<string>? visibleGroupCodes)
    {
        var (ok, msg, _) = await svc.SaveGroupsForObjectAsync(objectCode, groupCodes ?? [], "web", visibleGroupCodes);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowDetailData), new { objectcode = objectCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 11. Sys_Group / GetSysUser
// ═══════════════════════════════════════════════════════════════════════
public class SysGroupWave2Controller(ITurboBWave2Service svc) : Controller
{
    [HttpGet("/Sys_Group/GetSysUser")]
    public async Task<IActionResult> GetSysUser(string? groupcode, string? keyword)
    {
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/SysGroup/GetSysUser.cshtml", await svc.GetSysGroupUsersAsync(groupcode, keyword));
    }

    [HttpPost("/Sys_Group/SaveUserInGroup"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUserInGroup(string groupCode, List<string>? userCodes, string? mst, List<string>? visibleUserCodes, bool scoped = false)
    {
        var (ok, msg, _) = await svc.SaveUserInGroupAsync(groupCode, userCodes ?? [], mst, "web", visibleUserCodes, scoped);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetSysUser), new { groupcode = groupCode });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 12. Map_UserInNotifyType / BindDataMap_UserInNotifyType
// ═══════════════════════════════════════════════════════════════════════
public class MapUserInNotifyTypeController(ITurboBWave2Service svc) : Controller
{
    [HttpGet("/Map_UserInNotifyType")]
    [HttpGet("/Map_UserInNotifyType/Index")]
    [HttpGet("/Map_UserInNotifyType/BindDataMap_UserInNotifyType")]
    public async Task<IActionResult> BindDataMap_UserInNotifyType(string? keyword, string? mst)
    {
        return View("~/Views/MapUserInNotifyType/BindDataMap_UserInNotifyType.cshtml", await svc.GetNotifyMatrixAsync(keyword, mst));
    }

    [HttpPost("/Map_UserInNotifyType/SaveData"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveData(string? keyword, string? mst, List<string>? selectedCells, List<string>? allUserCodes, List<string>? allNotifyTypes)
    {
        var selectedSet = (selectedCells ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cells = new List<NotifyMapCellInput>();
        foreach (var uc in allUserCodes ?? [])
        {
            foreach (var nt in allNotifyTypes ?? [])
            {
                var key = $"{uc}||{nt}";
                cells.Add(new NotifyMapCellInput
                {
                    UserCode = uc,
                    NotifyType = nt,
                    FlagNotify = selectedSet.Contains(key) ? "1" : "0"
                });
            }
        }
        var (ok, msg, _) = await svc.SaveNotifyMatrixAsync(cells, "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataMap_UserInNotifyType), new { keyword, mst });
    }

    [HttpPost("/Map_UserInNotifyType/UpsertNotifyType"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpsertNotifyType(NotifyTypeInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpsertNotifyTypeAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataMap_UserInNotifyType));
    }
}
