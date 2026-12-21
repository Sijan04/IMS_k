using IMS.Shared;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.Web.Controllers;

// Diagnostic reports: write a draft (Radiologist/Doctor), confirm it (a different Doctor).
// The rules themselves are enforced by the API; this controller only shows pages.
[Authorize(Roles = AppRoles.AllStaff)]
public class DiagnosticsController : Controller
{
    private readonly ImsApiClient _api;
    public DiagnosticsController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(int? patientId, ReportStatus? status)
    {
        ViewData["PatientId"] = patientId;
        ViewData["Status"] = status;
        return View(await _api.GetDiagnosticsAsync(patientId, status));
    }

    public async Task<IActionResult> Details(int id) =>
        await _api.GetDiagnosticAsync(id) is { } r ? View(r) : NotFound();

    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<IActionResult> Create(int? patientId, int? imageId)
    {
        await FillListsAsync(patientId);
        return View(new DiagnosticReportEditDto { PatientId = patientId ?? 0, ImageId = imageId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<IActionResult> Create(DiagnosticReportEditDto report)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var created = await _api.CreateDiagnosticAsync(report);
                TempData["Message"] = $"Draft report {created.Id} saved. A different doctor must now confirm it.";
                return RedirectToAction(nameof(Details), new { id = created.Id });
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        await FillListsAsync(report.PatientId);
        return View(report);
    }

    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<IActionResult> Edit(int id)
    {
        var report = await _api.GetDiagnosticAsync(id);
        if (report is null) return NotFound();
        await FillListsAsync(report.PatientId);
        ViewData["ReportId"] = id;
        return View(new DiagnosticReportEditDto
        {
            PatientId = report.PatientId, ImageId = report.ImageId,
            Findings = report.Findings, Conclusion = report.Conclusion
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Clinicians)]
    public async Task<IActionResult> Edit(int id, DiagnosticReportEditDto report)
    {
        if (ModelState.IsValid)
        {
            try
            {
                if (!await _api.UpdateDiagnosticAsync(id, report)) return NotFound();
                TempData["Message"] = "Draft report updated.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        await FillListsAsync(report.PatientId);
        ViewData["ReportId"] = id;
        return View(report);
    }

    // POST /Diagnostics/Confirm/5
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Confirm(int id)
    {
        try
        {
            var confirmed = await _api.ConfirmDiagnosticAsync(id);
            TempData["Message"] = $"Report {id} confirmed by {confirmed.ConfirmedByName}. The patient's diagnosis is now \"{confirmed.Conclusion}\".";
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Doctor,Radiologist")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _api.DeleteDiagnosticAsync(id);
            TempData["Message"] = "Draft report deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private async Task FillListsAsync(int? patientId)
    {
        ViewData["Patients"] = (await _api.GetPatientsAsync())
            .Select(p => new SelectListItem($"{p.Id} - {p.FullName}", p.Id.ToString())).ToList();
        ViewData["Images"] = patientId is > 0
            ? (await _api.GetImagesAsync(patientId)).Select(i => new SelectListItem($"#{i.Id} {i.ImageType} - {i.Disease} ({i.Status})", i.Id.ToString())).ToList()
            : new List<SelectListItem>();
    }
}
