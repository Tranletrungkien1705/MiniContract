using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API Cấp phát Tenant Network, Hạn mức Hợp đồng, Phân phối Gói Mẫu &amp; Bootstrap Luồng ký
/// (chuyển đổi đầy đủ 27 Controller phân hệ ToolGenNetWork sang REST API v1).
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/network-provisioning")]
public sealed class ApiV1NetworkProvisioningController(INetworkProvisioningService svc) : ControllerBase
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private string Actor() => User?.Identity?.Name ?? "net-admin";

    [HttpGet("overview")]
    [Produces("application/json")]
    public async Task<IActionResult> Overview() => Ok(await svc.GetOverviewAsync());

    [HttpGet("networks")]
    [Produces("application/json")]
    public async Task<IActionResult> ListNetworks(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] string? packageCode,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var paged = await svc.SearchAsync(q, status, packageCode, page, pageSize);
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            items = paged.Items.Select(ProjectSummary)
        });
    }

    [HttpGet("networks/{id:int}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetNetwork(int id)
    {
        var item = await svc.GetAsync(id);
        if (item == null) return NotFound(new { error = $"Không tìm thấy Tenant Network #{id}." });
        return Ok(new
        {
            network = ProjectSummary(item),
            events = item.Events.OrderByDescending(e => e.ExecutedAtUtc).Select(e => new
            {
                e.Id,
                e.StepCode,
                e.StepName,
                e.ControllerScope,
                e.Status,
                e.Detail,
                e.Actor,
                e.ExecutedAtUtc
            })
        });
    }

    [HttpPost("networks")]
    [Produces("application/json")]
    public async Task<IActionResult> CreateNetwork([FromBody] NetworkProvisionUpsertInput input)
    {
        var (ok, msg, data) = await svc.CreateAsync(input, Actor());
        return ok
            ? Ok(new { ok, msg, data = ProjectSummary(data!) })
            : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("networks/{id:int}")]
    [Produces("application/json")]
    public async Task<IActionResult> UpdateNetwork(int id, [FromBody] NetworkProvisionUpsertInput input)
    {
        var (ok, msg, data) = await svc.UpdateAsync(id, input, Actor());
        return ok
            ? Ok(new { ok, msg, data = ProjectSummary(data!) })
            : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("networks/{id:int}")]
    [Produces("application/json")]
    public async Task<IActionResult> DeleteNetwork(int id)
    {
        var (ok, msg) = await svc.DeleteAsync(id);
        return ok ? Ok(new { ok, msg }) : NotFound(new { ok = false, error = msg });
    }

    [HttpPost("networks/{id:int}/provision")]
    [Produces("application/json")]
    public async Task<IActionResult> ProvisionFull(int id)
    {
        var (ok, msg, data) = await svc.ProvisionFullAsync(id, Actor());
        return ok ? Ok(new { ok, msg, data = ProjectSummary(data!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("networks/{id:int}/quota")]
    [Produces("application/json")]
    public async Task<IActionResult> AllocateQuota(int id, [FromBody] NetworkQuotaInput input)
    {
        var (ok, msg, data) = await svc.AllocateQuotaAsync(id, input, Actor());
        return ok ? Ok(new { ok, msg, data = ProjectSummary(data!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("networks/{id:int}/templates")]
    [Produces("application/json")]
    public async Task<IActionResult> DistributeTemplates(int id, [FromBody] NetworkTemplateSyncInput input)
    {
        var (ok, msg, data) = await svc.DistributeTemplatesAsync(id, input, Actor());
        return ok ? Ok(new { ok, msg, data = ProjectSummary(data!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("networks/{id:int}/workflow-bootstrap")]
    [Produces("application/json")]
    public async Task<IActionResult> BootstrapWorkflow(int id, [FromBody] NetworkWorkflowBootstrapInput input)
    {
        var (ok, msg, data) = await svc.BootstrapWorkflowAsync(id, input, Actor());
        return ok ? Ok(new { ok, msg, data = ProjectSummary(data!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("networks/{id:int}/toggle-status")]
    [Produces("application/json")]
    public async Task<IActionResult> ToggleStatus(int id, [FromBody] ToggleStatusReq req)
    {
        var (ok, msg, data) = await svc.ToggleStatusAsync(id, req.Active, Actor());
        return ok ? Ok(new { ok, msg, data = ProjectSummary(data!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("export.xlsx")]
    [Produces(XlsxContentType)]
    public async Task<IActionResult> ExportExcel([FromQuery] string? q, [FromQuery] string? status, [FromQuery] string? packageCode)
    {
        var bytes = await svc.ExportExcelAsync(q, status, packageCode);
        return File(bytes, XlsxContentType, $"TenantNetworks-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpGet("export.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportPdf([FromQuery] string? q, [FromQuery] string? status, [FromQuery] string? packageCode)
    {
        var bytes = await svc.ExportPdfAsync(q, status, packageCode);
        return File(bytes, "application/pdf", $"TenantNetworks-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    private static object ProjectSummary(Models.NetworkTenantProvision x) => new
    {
        x.Id,
        x.NetworkID,
        x.OrgIDSln,
        x.MST,
        x.TenantName,
        x.DealerCode,
        x.GovTaxID,
        x.ProvinceCode,
        x.BizFieldCode,
        x.BizSizeCode,
        x.AdminUserCode,
        x.AdminEmail,
        x.PackageCode,
        x.QuotaTotal,
        x.QuotaIssued,
        x.QuotaUsed,
        x.QuotaRemain,
        x.TemplateBundleCode,
        x.SeqPrefix,
        x.SeqLength,
        x.SigningMode,
        x.DefaultSignType,
        x.ChannelContract,
        x.ChannelOTP,
        x.FlagCheckOTP,
        x.FlagRBACBootstrapped,
        x.FlagTemplatesSynced,
        x.ProvisionStatus,
        x.WSUrlAddr,
        x.DBName,
        x.Remark,
        x.FlagActive,
        x.CreatedBy,
        x.CreatedAt,
        x.UpdatedAt,
        x.ProvisionedAt
    };
}

public sealed class ToggleStatusReq
{
    public bool Active { get; set; } = true;
}
