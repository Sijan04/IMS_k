using IMS.Api.Services;
using IMS.Shared.Dtos;
using IMS.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/reports")]
[Authorize(Roles = AppRoles.AllStaff)]
public class ReportsController : ImsControllerBase
{
    private readonly IReportService _reports;
    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("summary")]
    public Task<SummaryReportDto> Summary() => _reports.GetSummaryAsync();

    [HttpGet("patients/{id:int}/history")]
    public async Task<ActionResult<PatientHistoryDto>> History(int id) =>
        await _reports.GetPatientHistoryAsync(id) is { } h ? h : NotFound();
}
