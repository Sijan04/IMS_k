using IMS.Api.Services;
using IMS.Shared.Dtos;
using IMS.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/staff")]
[Authorize(Roles = AppRoles.AllStaff)]
public class StaffController : ImsControllerBase
{
    private readonly IStaffService _staff;
    public StaffController(IStaffService staff) => _staff = staff;

    [HttpGet]
    public Task<List<StaffDto>> GetAll(string? search) => _staff.GetAllAsync(search);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StaffDto>> Get(int id) =>
        await _staff.GetByIdAsync(id) is { } s ? s : NotFound();

    // POST api/staff  (optionally with Username/Password: the login gets the staff member's role)
    [HttpPost]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<ActionResult<StaffDto>> Create(StaffDto dto)
    {
        var (created, error) = await _staff.CreateAsync(dto);
        if (error is not null) return BadRequest(error);
        return CreatedAtAction(nameof(Get), new { id = created!.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Update(int id, StaffDto dto) =>
        await _staff.UpdateAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        var (found, error) = await _staff.DeleteAsync(id);
        if (!found) return NotFound();
        return error is null ? NoContent() : BadRequest(error);
    }
}
