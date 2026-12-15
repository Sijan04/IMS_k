using IMS.Api.Services;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[ApiController]
[Route("api/staff")]
public class StaffController : ControllerBase
{
    private readonly IStaffService _staff;
    public StaffController(IStaffService staff) => _staff = staff;

    [HttpGet]
    public Task<List<StaffDto>> GetAll(string? search) => _staff.GetAllAsync(search);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StaffDto>> Get(int id) =>
        await _staff.GetByIdAsync(id) is { } s ? s : NotFound();

    [HttpPost]
    public async Task<ActionResult<StaffDto>> Create(StaffDto dto)
    {
        var created = await _staff.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, StaffDto dto) =>
        await _staff.UpdateAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await _staff.DeleteAsync(id) ? NoContent() : NotFound();
}
