using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// Medical staff accounts.
public class StaffController : Controller
{
    private readonly ImsApiClient _api;
    public StaffController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _api.GetStaffAsync(search));
    }

    public async Task<IActionResult> Details(int id)
    {
        var staff = await _api.GetStaffMemberAsync(id);
        if (staff is null) return NotFound();
        ViewData["Tasks"] = await _api.GetTasksAsync(staffId: id);
        return View(staff);
    }

    public IActionResult Create() => View(new StaffDto());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffDto staff)
    {
        if (!ModelState.IsValid) return View(staff);
        var created = await _api.CreateStaffAsync(staff);
        TempData["Message"] = $"Staff member '{created.FullName}' created (ID {created.Id}).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id) =>
        await _api.GetStaffMemberAsync(id) is { } s ? View(s) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StaffDto staff)
    {
        if (id != staff.Id) return BadRequest();
        if (!ModelState.IsValid) return View(staff);
        if (!await _api.UpdateStaffAsync(id, staff)) return NotFound();
        TempData["Message"] = $"Staff member '{staff.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id) =>
        await _api.GetStaffMemberAsync(id) is { } s ? View(s) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _api.DeleteStaffAsync(id);
        TempData["Message"] = "Staff member deleted.";
        return RedirectToAction(nameof(Index));
    }
}
