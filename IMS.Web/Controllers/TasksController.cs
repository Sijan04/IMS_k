using IMS.Shared;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.Web.Controllers;

// Workflow tasks: time-stamped steps with a cost, assigned to staff.
[Authorize(Roles = AppRoles.AllStaff)]
public class TasksController : Controller
{
    private readonly ImsApiClient _api;
    public TasksController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(int? patientId, int? staffId, TaskState? state)
    {
        ViewData["PatientId"] = patientId;
        ViewData["StaffId"] = staffId;
        ViewData["State"] = state;
        return View(await _api.GetTasksAsync(patientId, staffId, state));
    }

    public async Task<IActionResult> Create(int? patientId)
    {
        await FillListsAsync(patientId);
        return View(new WorkflowTaskDto { PatientId = patientId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkflowTaskDto task)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var created = await _api.CreateTaskAsync(task);
                TempData["Message"] = $"Task '{created.Title}' created at {created.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}.";
                return RedirectToAction(nameof(Index), new { patientId = created.PatientId });
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        await FillListsAsync(task.PatientId);
        return View(task);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var task = await _api.GetTaskAsync(id);
        if (task is null) return NotFound();
        await FillListsAsync(task.PatientId);
        return View(task);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WorkflowTaskDto task)
    {
        if (id != task.Id) return BadRequest();
        if (ModelState.IsValid)
        {
            try
            {
                if (!await _api.UpdateTaskAsync(id, task)) return NotFound();
                TempData["Message"] = $"Task '{task.Title}' updated.";
                return RedirectToAction(nameof(Index), new { patientId = task.PatientId });
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        await FillListsAsync(task.PatientId);
        return View(task);
    }

    [Authorize(Roles = "Administrator,Doctor")]
    public async Task<IActionResult> Delete(int id) =>
        await _api.GetTaskAsync(id) is { } t ? View(t) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Doctor")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _api.DeleteTaskAsync(id);
        TempData["Message"] = "Task deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillListsAsync(int? patientId)
    {
        ViewData["Patients"] = (await _api.GetPatientsAsync())
            .Select(p => new SelectListItem($"{p.Id} - {p.FullName}", p.Id.ToString())).ToList();
        ViewData["Staff"] = (await _api.GetStaffAsync())
            .Select(s => new SelectListItem($"{s.Id} - {s.FullName} ({s.Role})", s.Id.ToString())).ToList();
        ViewData["Images"] = patientId is > 0
            ? (await _api.GetImagesAsync(patientId)).Select(i => new SelectListItem($"{i.Id} - {i.ImageType} / {i.Disease}", i.Id.ToString())).ToList()
            : new List<SelectListItem>();
    }
}
