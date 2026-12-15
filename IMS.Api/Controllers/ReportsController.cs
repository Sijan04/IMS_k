using IMS.Api.Services;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;
    public ReportsController(IReportService reports) => _reports = reports;

    // GET api/reports/summary  -> totals of patients, staff, images and cost
    [HttpGet("summary")]
    public Task<SummaryReportDto> Summary() => _reports.GetSummaryAsync();

    // GET api/reports/patients/5/history
    [HttpGet("patients/{id:int}/history")]
    public async Task<ActionResult<PatientHistoryDto>> History(int id) =>
        await _reports.GetPatientHistoryAsync(id) is { } h ? h : NotFound();
}
