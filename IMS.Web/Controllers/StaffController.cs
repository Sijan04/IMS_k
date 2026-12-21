using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using IMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// Medical staff accounts.
[Authorize(Roles = AppRoles.AllStaff)]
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

    [Authorize(Roles = AppRoles.Administrator)]
    public IActionResult Create() => View(new StaffDto());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create(StaffDto staff)
    {
        if (!ModelState.IsValid) return View(staff);
        try
        {
            var created = await _api.CreateStaffAsync(staff);
            TempData["Message"] = $"Staff member '{created.FullName}' created (ID {created.Id})"
                + (created.Username is null ? "." : $" with login '{created.Username}'.");
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", ex.Message);
            return View(staff);
        }
    }

    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id) =>
        await _api.GetStaffMemberAsync(id) is { } s ? View(s) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id, StaffDto staff)
    {
        if (id != staff.Id) return BadRequest();
        if (!ModelState.IsValid) return View(staff);
        if (!await _api.UpdateStaffAsync(id, staff)) return NotFound();
        TempData["Message"] = $"Staff member '{staff.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id) =>
        await _api.GetStaffMemberAsync(id) is { } s ? View(s) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _api.DeleteStaffAsync(id);
            TempData["Message"] = "Staff member deleted.";
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
