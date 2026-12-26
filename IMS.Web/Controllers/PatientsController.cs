// AI-generated change (Claude, Anthropic): clear message when linked records block a delete. Not part of the CI7250 submission.
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using IMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

[Authorize(Roles = AppRoles.AllStaff)]
public class PatientsController : Controller
{
    private readonly ImsApiClient _api;
    public PatientsController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(string? search)
    {
        var patients = await _api.GetPatientsAsync(search);
        ViewData["Search"] = search;
        ViewData["Total"] = string.IsNullOrWhiteSpace(search) ? patients.Count : (await _api.GetPatientsAsync()).Count;
        return View(patients);
    }

    public async Task<IActionResult> Details(int id) =>
        await _api.GetPatientAsync(id) is { } p ? View(p) : NotFound();

    public async Task<IActionResult> History(int id) =>
        await _api.GetPatientHistoryAsync(id) is { } h ? View(h) : NotFound();

    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public IActionResult Create() => View(new PatientDto());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public async Task<IActionResult> Create(PatientDto patient)
    {
        if (!ModelState.IsValid) return View(patient);
        try
        {
            var created = await _api.CreatePatientAsync(patient);
            TempData["Message"] = $"Patient '{created.FullName}' created (ID {created.Id})"
                + (created.Username is null ? "." : $" with login '{created.Username}'.");
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", ex.Message);
            return View(patient);
        }
    }

    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public async Task<IActionResult> Edit(int id) =>
        await _api.GetPatientAsync(id) is { } p ? View(p) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public async Task<IActionResult> Edit(int id, PatientDto patient)
    {
        if (id != patient.Id) return BadRequest();
        if (!ModelState.IsValid) return View(patient);
        if (!await _api.UpdatePatientAsync(id, patient)) return NotFound();
        TempData["Message"] = $"Patient '{patient.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id) =>
        await _api.GetPatientAsync(id) is { } p ? View(p) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _api.DeletePatientAsync(id);
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            // Linked records block the delete: show the API's explanation on the delete page.
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Delete), new { id });
        }
        TempData["Message"] = "Patient deleted (with their images, tasks and reports).";
        return RedirectToAction(nameof(Index));
    }
}
