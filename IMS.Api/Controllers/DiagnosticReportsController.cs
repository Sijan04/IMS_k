using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/diagnostics")]
[Authorize(Roles = AppRoles.AllStaff)]
public class DiagnosticReportsController : ImsControllerBase
{
    private readonly IDiagnosticReportService _reports;
    public DiagnosticReportsController(IDiagnosticReportService reports) => _reports = reports;

    [HttpGet]
    public Task<List<DiagnosticReportDto>> Search(int? patientId, ReportStatus? status) =>
        _reports.SearchAsync(patientId, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DiagnosticReportDto>> Get(int id) =>
        await _reports.GetByIdAsync(id) is { } r ? r : NotFound();

    [HttpPost]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<ActionResult<DiagnosticReportDto>> Create(DiagnosticReportEditDto dto) =>
        ToResponse(await _reports.CreateAsync(dto));

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<ActionResult<DiagnosticReportDto>> Update(int id, DiagnosticReportEditDto dto) =>
        ToResponse(await _reports.UpdateAsync(id, dto));

    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<ActionResult<DiagnosticReportDto>> Confirm(int id) =>
        ToResponse(await _reports.ConfirmAsync(id));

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
