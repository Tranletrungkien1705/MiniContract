using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1EnvelopesFieldsController(IContractSignatureFieldsService fieldsSvc) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? "legal-ops";

    [HttpGet("envelopes/{id:int}/fields")]
    [HttpGet("contracts/{id:int}/signature-fields")]
    public async Task<IActionResult> GetFields(int id, CancellationToken ct)
    {
        var data = await fieldsSvc.GetFieldsAsync(id, ct);
        return data == null ? NotFound(new { error = "Không tìm thấy hợp đồng." }) : Ok(data);
    }

    [HttpPut("envelopes/{id:int}/fields")]
    [HttpPut("contracts/{id:int}/signature-fields")]
    public async Task<IActionResult> SaveFields(int id, [FromBody] SaveDocumentSignatureFieldsRequest req, CancellationToken ct)
    {
        var (ok, msg, data) = await fieldsSvc.SaveFieldsAsync(id, req, Actor(), ct);
        return ok ? Ok(data) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("envelopes/{id:int}/apply-signed-fields")]
    [HttpPost("contracts/{id:int}/apply-signed-fields")]
    public async Task<IActionResult> ApplySignedFields(int id, [FromBody] ApplySignedFieldsRequest? req, CancellationToken ct)
    {
        var (ok, msg, data, _) = await fieldsSvc.ApplySignedFieldsAsync(id, req, Actor(), ct);
        return ok ? Ok(data) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("envelopes/{id:int}/signed-fields.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> DownloadSignedFieldsPdf(int id, CancellationToken ct)
    {
        var pdfBytes = await fieldsSvc.RenderSignedFieldsPdfAsync(id, ct);
        if (pdfBytes == null) return NotFound(new { error = "Không tìm thấy hợp đồng." });
        return File(pdfBytes, "application/pdf", $"HopDong-{id}-signed-fields.pdf");
    }
}
