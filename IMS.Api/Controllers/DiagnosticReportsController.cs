using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

// Diagnostic reports: Radiologists/Doctors write drafts, a different Doctor confirms them.
[Route("api/diagnostics")]
[Authorize(Roles = AppRoles.AllStaff)]
public class DiagnosticReportsController : ImsControllerBase
{
    private readonly IDiagnosticReportService _reports;
    public DiagnosticReportsController(IDiagnosticReportService reports) => _reports = reports;

    // GET api/diagnostics?patientId=1&status=Draft
    [HttpGet]
    public Task<List<DiagnosticReportDto>> Search(int? patientId, ReportStatus? status) =>
        _reports.SearchAsync(patientId, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DiagnosticReportDto>> Get(int id) =>
        await _reports.GetByIdAsync(id) is { } r ? r : NotFound();

    // POST api/diagnostics  -> new Draft written by the logged-in clinician
    [HttpPost]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<ActionResult<DiagnosticReportDto>> Create(DiagnosticReportEditDto dto) =>
        ToResponse(await _reports.CreateAsync(dto));

    // PUT api/diagnostics/5  -> author edits their draft
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<ActionResult<DiagnosticReportDto>> Update(int id, DiagnosticReportEditDto dto) =>
        ToResponse(await _reports.UpdateAsync(id, dto));

    // POST api/diagnostics/5/confirm  -> a different Doctor confirms; the report is then locked
    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<ActionResult<DiagnosticReportDto>> Confirm(int id) =>
        ToResponse(await _reports.ConfirmAsync(id));

    // DELETE api/diagnostics/5  -> drafts only
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator,Doctor,Radiologist")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _reports.DeleteAsync(id);
        return result.Kind switch
        {
            ResultKind.Ok => NoContent(),
            ResultKind.NotFound => NotFound(),
            ResultKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, result.Error),
            _ => BadRequest(result.Error)
        };
    }
}
