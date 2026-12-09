using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Enterprise Contract Governance APIs:
/// - Multi-Party Sequential/Parallel Workflow (Draft -> LegalReview -> WaitingPartyA -> WaitingPartyB -> FullyExecuted -> Amended/Terminated/Expired)
/// - Contract Renewal & Expiry Dashboard (30/60/90d)
/// - Bulk Signing Audit & Clause Template Versioning
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/contract-pro")]
[Produces("application/json")]
public class ApiV1ContractProController(IContractEnterpriseService ent) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? "legal-ops";

    // ── 1. Multi-Party Workflow ──

    [HttpGet("workflows")]
    public async Task<IActionResult> ListWorkflows([FromQuery] string? workflowStage, [FromQuery] string? signingMode, [FromQuery] string? q)
        => Ok(new { items = await ent.ListWorkflowContractsAsync(workflowStage, signingMode, q) });

    [HttpGet("workflows/{id:int}/audits")]
    public async Task<IActionResult> GetWorkflowAudits(int id)
        => Ok(new { items = await ent.GetWorkflowAuditsAsync(id) });

    [HttpPost("workflows/{id:int}/transition")]
    public async Task<IActionResult> Transition(int id, [FromBody] WorkflowTransitionReq req)
    {
        var (ok, msg, data) = await ent.TransitionWorkflowStageAsync(id, req, Actor());
        return ok ? Ok(new { ok, msg, workflowStage = data?.WorkflowStage, signingMode = data?.SigningMode }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("workflows/{id:int}/sign-party")]
    public async Task<IActionResult> SignParty(int id, [FromBody] ProSignPartyReq req)
    {
        var (ok, msg, data) = await ent.SignPartyWithModeAsync(id, req, Actor());
        return ok ? Ok(new { ok, msg, workflowStage = data?.WorkflowStage, status = data?.Status }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("workflows/{id:int}/amend")]
    public async Task<IActionResult> Amend(int id, [FromBody] AmendContractReq req)
    {
        var (ok, msg, amendment) = await ent.AmendContractAsync(id, req, Actor());
        return ok ? Ok(new { ok, msg, amendmentId = amendment?.Id, amendmentCode = amendment?.Code }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("workflows/{id:int}/terminate")]
    public async Task<IActionResult> Terminate(int id, [FromBody] TerminateContractReq req)
    {
        var (ok, msg) = await ent.TerminateOrExpireContractAsync(id, req, Actor());
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ── 2. Renewal / Expiry Alert Dashboard (30 / 60 / 90 days) ──

    [HttpGet("renewals/dashboard")]
    public async Task<IActionResult> RenewalDashboard([FromQuery] int horizonDays = 90)
        => Ok(await ent.GetRenewalExpiryDashboardAsync(Math.Clamp(horizonDays, 7, 365)));

    [HttpPost("renewals/{id:int}/renew")]
    public async Task<IActionResult> RenewContract(int id, [FromBody] RenewContractReq req)
    {
        var (ok, msg, renewed) = await ent.RenewContractAsync(id, req, Actor());
        return ok ? Ok(new { ok, msg, contractId = renewed?.Id, code = renewed?.Code }) : BadRequest(new { ok = false, error = msg });
    }

    // ── 3. Bulk Signing Audit & Clause Template Versioning ──

    [HttpPost("bulk-sign")]
    public async Task<IActionResult> ExecuteBulkSign([FromBody] ESignMultiInput req, [FromQuery] bool isRemote = false)
    {
        if (req.ContractIds == null || req.ContractIds.Count == 0)
            return BadRequest(new { ok = false, error = "Cần chọn ít nhất 1 hợp đồng để ký lô." });
        var (result, audit) = await ent.ExecuteBulkSignWithAuditAsync(req, isRemote, Actor());
        return Ok(new { ok = true, result, audit });
    }

    [HttpGet("bulk-sign-audits")]
    public async Task<IActionResult> ListBulkAudits([FromQuery] string? q)
        => Ok(new { items = await ent.ListBulkSignAuditsAsync(q) });

    [HttpGet("clauses")]
    public async Task<IActionResult> ListClauses([FromQuery] string? category, [FromQuery] string? q, [FromQuery] bool currentOnly = false)
        => Ok(new { items = await ent.ListClauseTemplatesAsync(category, q, currentOnly) });

    [HttpPost("clauses")]
    public async Task<IActionResult> CreateClauseVersion([FromBody] ClauseVersionCreateReq req)
    {
        var (ok, msg, data) = await ent.CreateClauseVersionAsync(req, Actor());
        return ok ? Ok(new { ok, msg, data }) : BadRequest(new { ok = false, error = msg });
    }
}
