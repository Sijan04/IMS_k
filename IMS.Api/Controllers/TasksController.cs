using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/tasks")]
[Authorize(Roles = AppRoles.AllStaff)]
public class TasksController : ImsControllerBase
{
    private readonly IWorkflowTaskService _tasks;
    public TasksController(IWorkflowTaskService tasks) => _tasks = tasks;

    // GET api/tasks?patientId=1&staffId=2&state=Pending
    [HttpGet]
    public Task<List<WorkflowTaskDto>> Search(int? patientId, int? staffId, TaskState? state) =>
        _tasks.SearchAsync(patientId, staffId, state);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkflowTaskDto>> Get(int id) =>
        await _tasks.GetByIdAsync(id) is { } t ? t : NotFound();

    [HttpPost]
    public async Task<ActionResult<WorkflowTaskDto>> Create(WorkflowTaskDto dto)
    {
        var (task, error) = await _tasks.CreateAsync(dto);
        if (error is not null) return BadRequest(error);
        return CreatedAtAction(nameof(Get), new { id = task!.Id }, task);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, WorkflowTaskDto dto)
    {
        var (found, error) = await _tasks.UpdateAsync(id, dto);
        if (!found) return NotFound();
        return error is null ? NoContent() : BadRequest(error);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator,Doctor")]
    public async Task<IActionResult> Delete(int id) =>
        await _tasks.DeleteAsync(id) ? NoContent() : NotFound();
}
