using IMS.Web.Models;
using IMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// new MVC controller for patient CRUD; all data access goes through IPatientService.
public class PatientsController : Controller
{
    private readonly IPatientService _patients;

    public PatientsController(IPatientService patients) => _patients = patients;

    // GET: /Patients?search=...
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        ViewData["Total"] = await _patients.CountAsync();
        return View(await _patients.GetAllAsync(search));
    }

    // GET: /Patients/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var patient = await _patients.GetByIdAsync(id);
        return patient is null ? NotFound() : View(patient);
    }

    // GET: /Patients/Create
    public IActionResult Create() => View(new Patient());

    // POST: /Patients/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Patient patient)
    {
        if (!ModelState.IsValid) return View(patient);
        await _patients.CreateAsync(patient);
        TempData["Message"] = $"Patient '{patient.FullName}' created (ID {patient.Id}).";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Patients/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var patient = await _patients.GetByIdAsync(id);
        return patient is null ? NotFound() : View(patient);
    }

    // POST: /Patients/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Patient patient)
    {
        if (id != patient.Id) return BadRequest();
        if (!ModelState.IsValid) return View(patient);
        if (!await _patients.UpdateAsync(patient)) return NotFound();
        TempData["Message"] = $"Patient '{patient.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Patients/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var patient = await _patients.GetByIdAsync(id);
        return patient is null ? NotFound() : View(patient);
    }

    // POST: /Patients/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _patients.DeleteAsync(id);
        TempData["Message"] = "Patient deleted.";
        return RedirectToAction(nameof(Index));
    }
}
