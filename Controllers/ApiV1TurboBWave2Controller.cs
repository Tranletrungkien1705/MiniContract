using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API v1 cho 12 màn Turbo-B Wave 2:
/// - LoadMst_ContractType, LoadMst_Province, LoadMst_District, LoadMst_Ward
/// - LoadMst_Area, LoadMst_Customer, LoadMst_CustomerGroup, LoadMst_CustomerSource, LoadMst_GovIDType
/// - Sys_Access/ShowDetailData, Sys_Group/GetSysUser, Map_UserInNotifyType
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave2Controller(ITurboBWave2Service svc) : ControllerBase
{
    private IActionResult FailNotFoundOrBadRequest(string msg)
        => msg.StartsWith("Không tìm thấy", StringComparison.OrdinalIgnoreCase)
            ? NotFound(new { error = msg })
            : BadRequest(new { error = msg });

    // ── 1: LoadMst_ContractType ─────────────────────────────────────────
    [HttpGet("loaddata/contract-types")]
    public async Task<IActionResult> ListContractTypes([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchContractTypesAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectContractType) });
    }

    [HttpGet("loaddata/contract-types/{code}")]
    public async Task<IActionResult> GetContractType(string code)
    {
        var row = await svc.GetContractTypeAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy loại hợp đồng." }) : Ok(ProjectContractType(row));
    }

    [HttpPost("loaddata/contract-types")]
    public async Task<IActionResult> CreateContractType([FromBody] ContractTypeW2Input input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateContractTypeAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectContractType(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/contract-types/{code}")]
    [HttpPatch("loaddata/contract-types/{code}")]
    public async Task<IActionResult> UpdateContractType(string code, [FromBody] ContractTypeW2PatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateContractTypeAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectContractType(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/contract-types/{code}")]
    public async Task<IActionResult> DeleteContractType(string code)
    {
        var (ok, msg) = await svc.DeleteContractTypeAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 2: LoadMst_Province ─────────────────────────────────────────────
    [HttpGet("loaddata/provinces")]
    public async Task<IActionResult> ListProvinces([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchProvincesAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectProvince) });
    }

    [HttpGet("loaddata/provinces/{code}")]
    public async Task<IActionResult> GetProvince(string code)
    {
        var row = await svc.GetProvinceAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy Tỉnh/TP." }) : Ok(ProjectProvince(row));
    }

    [HttpPost("loaddata/provinces")]
    public async Task<IActionResult> CreateProvince([FromBody] ProvinceInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateProvinceAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectProvince(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/provinces/{code}")]
    [HttpPatch("loaddata/provinces/{code}")]
    public async Task<IActionResult> UpdateProvince(string code, [FromBody] ProvincePatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateProvinceAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectProvince(data!) }) : NotFound(new { error = msg });
    }

    [HttpDelete("loaddata/provinces/{code}")]
    public async Task<IActionResult> DeleteProvince(string code)
    {
        var (ok, msg) = await svc.DeleteProvinceAsync(code);
        return ok ? Ok(new { ok, msg }) : NotFound(new { error = msg });
    }

    // ── 3: LoadMst_District ─────────────────────────────────────────────
    [HttpGet("loaddata/districts")]
    public async Task<IActionResult> ListDistricts([FromQuery] string? provinceCode, [FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchDistrictsAsync(provinceCode, q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectDistrict) });
    }

    [HttpGet("loaddata/districts/{code}")]
    public async Task<IActionResult> GetDistrict(string code)
    {
        var row = await svc.GetDistrictAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy Quận/Huyện." }) : Ok(ProjectDistrict(row));
    }

    [HttpPost("loaddata/districts")]
    public async Task<IActionResult> CreateDistrict([FromBody] DistrictInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateDistrictAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectDistrict(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/districts/{code}")]
    [HttpPatch("loaddata/districts/{code}")]
    public async Task<IActionResult> UpdateDistrict(string code, [FromBody] DistrictPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateDistrictAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectDistrict(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/districts/{code}")]
    public async Task<IActionResult> DeleteDistrict(string code)
    {
        var (ok, msg) = await svc.DeleteDistrictAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 4: LoadMst_Ward ─────────────────────────────────────────────────
    [HttpGet("loaddata/wards")]
    public async Task<IActionResult> ListWards([FromQuery] string? provinceCode, [FromQuery] string? districtCode, [FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchWardsAsync(provinceCode, districtCode, q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectWard) });
    }

    [HttpGet("loaddata/wards/{code}")]
    public async Task<IActionResult> GetWard(string code)
    {
        var row = await svc.GetWardAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy Phường/Xã." }) : Ok(ProjectWard(row));
    }

    [HttpPost("loaddata/wards")]
    public async Task<IActionResult> CreateWard([FromBody] WardInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateWardAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectWard(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/wards/{code}")]
    [HttpPatch("loaddata/wards/{code}")]
    public async Task<IActionResult> UpdateWard(string code, [FromBody] WardPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateWardAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectWard(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/wards/{code}")]
    public async Task<IActionResult> DeleteWard(string code)
    {
        var (ok, msg) = await svc.DeleteWardAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 5: LoadMst_Area ─────────────────────────────────────────────────
    [HttpGet("loaddata/areas")]
    public async Task<IActionResult> ListAreas([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchAreasAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectArea) });
    }

    [HttpGet("loaddata/areas/{code}")]
    public async Task<IActionResult> GetArea(string code)
    {
        var row = await svc.GetAreaAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy khu vực." }) : Ok(ProjectArea(row));
    }

    [HttpPost("loaddata/areas")]
    public async Task<IActionResult> CreateArea([FromBody] AreaInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateAreaAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectArea(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/areas/{code}")]
    [HttpPatch("loaddata/areas/{code}")]
    public async Task<IActionResult> UpdateArea(string code, [FromBody] AreaPatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateAreaAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectArea(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/areas/{code}")]
    public async Task<IActionResult> DeleteArea(string code)
    {
        var (ok, msg) = await svc.DeleteAreaAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 6: LoadMst_Customer ─────────────────────────────────────────────
    [HttpGet("loaddata/customers")]
    public async Task<IActionResult> ListCustomersLookup([FromQuery] string? q, [FromQuery] string? areaCode, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchCustomersLookupAsync(q, areaCode, flagActive, page, pageSize);
        return Ok(new
        {
            res.TotalCount,
            res.Page,
            res.PageSize,
            res.TotalPages,
            items = res.Items.Select(c => new
            {
                c.Id,
                c.CustomerCodeSys,
                c.CustomerCode,
                c.CustomerName,
                c.CustomerAddress,
                c.AreaCode,
                ma_AreaName = c.AreaName,
                c.ContactName,
                c.ContactPhone,
                c.ContactEmail,
                c.FlagActive
            })
        });
    }

    // ── 7: LoadMst_CustomerGroup ────────────────────────────────────────
    [HttpGet("loaddata/customer-groups")]
    public async Task<IActionResult> ListCustomerGroups([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchCustomerGroupsAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectCustomerGroup) });
    }

    [HttpGet("loaddata/customer-groups/{code}")]
    public async Task<IActionResult> GetCustomerGroup(string code)
    {
        var row = await svc.GetCustomerGroupAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy nhóm khách hàng." }) : Ok(ProjectCustomerGroup(row));
    }

    [HttpPost("loaddata/customer-groups")]
    public async Task<IActionResult> CreateCustomerGroup([FromBody] CustomerGroupW2Input input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateCustomerGroupAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerGroup(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/customer-groups/{code}")]
    [HttpPatch("loaddata/customer-groups/{code}")]
    public async Task<IActionResult> UpdateCustomerGroup(string code, [FromBody] CustomerGroupW2PatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateCustomerGroupAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerGroup(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/customer-groups/{code}")]
    public async Task<IActionResult> DeleteCustomerGroup(string code)
    {
        var (ok, msg) = await svc.DeleteCustomerGroupAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 8: LoadMst_CustomerSource ───────────────────────────────────────
    [HttpGet("loaddata/customer-sources")]
    public async Task<IActionResult> ListCustomerSources([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchCustomerSourcesAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectCustomerSource) });
    }

    [HttpGet("loaddata/customer-sources/{code}")]
    public async Task<IActionResult> GetCustomerSource(string code)
    {
        var row = await svc.GetCustomerSourceAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy nguồn khách hàng." }) : Ok(ProjectCustomerSource(row));
    }

    [HttpPost("loaddata/customer-sources")]
    public async Task<IActionResult> CreateCustomerSource([FromBody] CustomerSourceW2Input input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateCustomerSourceAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerSource(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/customer-sources/{code}")]
    [HttpPatch("loaddata/customer-sources/{code}")]
    public async Task<IActionResult> UpdateCustomerSource(string code, [FromBody] CustomerSourceW2PatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateCustomerSourceAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectCustomerSource(data!) }) : FailNotFoundOrBadRequest(msg);
    }

    [HttpDelete("loaddata/customer-sources/{code}")]
    public async Task<IActionResult> DeleteCustomerSource(string code)
    {
        var (ok, msg) = await svc.DeleteCustomerSourceAsync(code);
        return ok ? Ok(new { ok, msg }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 9: LoadMst_GovIDType ────────────────────────────────────────────
    [HttpGet("loaddata/gov-id-types")]
    public async Task<IActionResult> ListGovIdTypes([FromQuery] string? q, [FromQuery] bool? flagActive, [FromQuery] int page = 0, [FromQuery] int pageSize = 20)
    {
        var res = await svc.SearchGovIdTypesAsync(q, flagActive, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.TotalPages, items = res.Items.Select(ProjectGovIdType) });
    }

    [HttpGet("loaddata/gov-id-types/{code}")]
    public async Task<IActionResult> GetGovIdType(string code)
    {
        var row = await svc.GetGovIdTypeAsync(code);
        return row == null ? NotFound(new { error = "Không tìm thấy loại giấy tờ." }) : Ok(ProjectGovIdType(row));
    }

    [HttpPost("loaddata/gov-id-types")]
    public async Task<IActionResult> CreateGovIdType([FromBody] GovIdTypeInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.CreateGovIdTypeAsync(input);
        return ok ? Ok(new { ok, msg, data = ProjectGovIdType(data!) }) : BadRequest(new { error = msg });
    }

    [HttpPut("loaddata/gov-id-types/{code}")]
    [HttpPatch("loaddata/gov-id-types/{code}")]
    public async Task<IActionResult> UpdateGovIdType(string code, [FromBody] GovIdTypePatchInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpdateGovIdTypeAsync(code, input);
        return ok ? Ok(new { ok, msg, data = ProjectGovIdType(data!) }) : NotFound(new { error = msg });
    }

    [HttpDelete("loaddata/gov-id-types/{code}")]
    public async Task<IActionResult> DeleteGovIdType(string code)
    {
        var (ok, msg) = await svc.DeleteGovIdTypeAsync(code);
        return ok ? Ok(new { ok, msg }) : NotFound(new { error = msg });
    }

    // ── 10: Sys_Access/ShowDetailData ───────────────────────────────────
    [HttpGet("sys-access/objects/{objectCode}/groups")]
    public async Task<IActionResult> GetGroupsForObject(string objectCode, [FromQuery] string? q)
    {
        var vm = await svc.GetSysAccessDetailDataAsync(objectCode, q);
        return Ok(new
        {
            vm.ObjectCode,
            selectedObject = vm.SelectedObject,
            assignedGroupCodes = vm.AssignedGroupCodes.OrderBy(x => x).ToList(),
            accesses = vm.Accesses.Select(a => new
            {
                a.GroupCode,
                a.ObjectCode,
                a.so_ObjectCode,
                a.so_ObjectName,
                a.so_ObjectType,
                a.so_ServiceCode,
                a.so_FlagExecModal,
                a.so_FlagActive,
                a.LogLUDTimeUTC,
                a.LogLUBy
            })
        });
    }

    [HttpPut("sys-access/objects/{objectCode}/groups")]
    public async Task<IActionResult> SaveGroupsForObject(string objectCode, [FromBody] SaveGroupsForObjectRequest req)
    {
        var (ok, msg, data) = await svc.SaveGroupsForObjectAsync(objectCode, req.GroupCodes ?? [], req.Actor ?? "api", req.VisibleGroupCodes);
        return ok ? Ok(new { ok, msg, assignedCount = data.Count, groupCodes = data.Select(x => x.GroupCode).ToList() }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 11: Sys_Group/GetSysUser ────────────────────────────────────────
    [HttpGet("sys-groups/{code}/users")]
    public async Task<IActionResult> GetGroupUsers(string code, [FromQuery] string? q)
    {
        var vm = await svc.GetSysGroupUsersAsync(code, q);
        return Ok(new
        {
            vm.GroupCode,
            group = vm.Group,
            assignedUserCodes = vm.AssignedUserCodes.OrderBy(x => x).ToList(),
            usersInGroup = vm.UsersInGroup.Select(u => new
            {
                u.GroupCode,
                u.UserCode,
                u.MST,
                u.LogLUDTimeUTC,
                u.LogLUBy
            }),
            allUsers = vm.AllUsers.Select(u => new { u.UserCode, u.UserName, u.EMail, u.DepartmentName, u.FlagActive })
        });
    }

    [HttpPut("sys-groups/{code}/users")]
    public async Task<IActionResult> SaveGroupUsers(string code, [FromBody] SaveUsersInGroupRequest req)
    {
        var (ok, msg, data) = await svc.SaveUserInGroupAsync(code, req.UserCodes ?? [], req.MST, req.Actor ?? "api", req.VisibleUserCodes, req.Scoped);
        return ok ? Ok(new { ok, msg, assignedCount = data.Count, userCodes = data.Select(x => x.UserCode).ToList() }) : FailNotFoundOrBadRequest(msg);
    }

    // ── 12: Map_UserInNotifyType ────────────────────────────────────────
    [HttpGet("notify-maps")]
    public async Task<IActionResult> GetNotifyMaps([FromQuery] string? q, [FromQuery] string? mst)
    {
        var vm = await svc.GetNotifyMatrixAsync(q, mst);
        return Ok(new
        {
            vm.Keyword,
            vm.Mst,
            users = vm.Users.Select(u => new { u.UserCode, u.UserName, u.LogLUDTimeUTC, u.LogLUBy }),
            notifyTypes = vm.NotifyTypes.Select(t => new { t.NotifyType, t.NotifyDesc, t.DefaultActive, t.LogLUDTimeUTC, t.LogLUBy }),
            mappings = vm.Mappings.Select(m => new { m.UserCode, m.NotifyType, m.FlagNotify, m.LogLUDTimeUTC, m.LogLUBy })
        });
    }

    [HttpPut("notify-maps")]
    public async Task<IActionResult> SaveNotifyMaps([FromBody] SaveNotifyMatrixRequest req)
    {
        var (ok, msg, count) = await svc.SaveNotifyMatrixAsync(req.Cells ?? [], req.Actor ?? "api");
        return ok ? Ok(new { ok, msg, updated = count }) : BadRequest(new { error = msg });
    }

    [HttpPost("notify-types")]
    public async Task<IActionResult> UpsertNotifyType([FromBody] NotifyTypeInput input)
    {
        input.Actor ??= "api";
        var (ok, msg, data) = await svc.UpsertNotifyTypeAsync(input);
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { error = msg });
    }

    // ── Projection Helpers (100% cột nguồn) ─────────────────────────────
    private static object ProjectContractType(ContractType x) => new
    {
        x.Id,
        ContractType = x.Code,
        ContractTypeName = x.Name,
        x.Description,
        x.OrgID,
        x.NetworkID,
        x.BodyTemplate,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectProvince(ProvinceMaster x) => new
    {
        x.Id,
        x.ProvinceCode,
        x.ProvinceName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectDistrict(DistrictMaster x) => new
    {
        x.Id,
        x.DistrictCode,
        x.ProvinceCode,
        x.DistrictName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectWard(WardMaster x) => new
    {
        x.Id,
        x.WardCode,
        x.NetworkID,
        x.ProvinceCode,
        x.DistrictCode,
        x.WardName,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectArea(AreaMaster x) => new
    {
        x.Id,
        x.OrgID,
        x.AreaCode,
        x.NetworkID,
        x.AreaCodeParent,
        x.AreaBUCode,
        x.AreaBUPattern,
        x.AreaLevel,
        x.AreaName,
        HlevelTitle = new string('—', x.AreaLevel) + (x.AreaLevel > 0 ? " " : "") + x.AreaName,
        x.AreaDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectCustomerGroup(CustomerGroup x) => new
    {
        x.Id,
        x.OrgID,
        x.CustomerGrpCode,
        x.NetworkID,
        x.CustomerGrpCodeParent,
        x.CustomerGrpBUCode,
        x.CustomerGrpBUPattern,
        x.CustomerGrpLevel,
        x.CustomerGrpName,
        HlevelTitle = new string('—', x.CustomerGrpLevel) + (x.CustomerGrpLevel > 0 ? " " : "") + x.CustomerGrpName,
        x.CustomerGrpDesc,
        x.CodeGuid,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectCustomerSource(CustomerSource x) => new
    {
        x.Id,
        x.OrgID,
        x.CustomerSourceCode,
        x.NetworkID,
        x.CustomerSourceCodeParent,
        x.CustomerSourceBUCode,
        x.CustomerSourceBUPattern,
        x.CustomerSourceLevel,
        x.CustomerSourceName,
        HlevelTitle = new string('—', x.CustomerSourceLevel) + (x.CustomerSourceLevel > 0 ? " " : "") + x.CustomerSourceName,
        x.CustomerSourceDesc,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };

    private static object ProjectGovIdType(GovIdTypeMaster x) => new
    {
        x.Id,
        x.GovIDType,
        x.NetworkID,
        x.GovIDTypeName,
        x.Remark,
        x.FlagActive,
        x.LogLUDTimeUTC,
        x.LogLUBy
    };
}

public record SaveGroupsForObjectRequest(List<string>? GroupCodes, string? Actor, List<string>? VisibleGroupCodes = null);
public record SaveUsersInGroupRequest(List<string>? UserCodes, string? MST, string? Actor, List<string>? VisibleUserCodes = null, bool Scoped = false);
public record SaveNotifyMatrixRequest(List<NotifyMapCellInput>? Cells, string? Actor);
