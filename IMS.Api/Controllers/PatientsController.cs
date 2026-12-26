using IMS.Api.Services;
using IMS.Shared.Dtos;
using IMS.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/patients")]
[Authorize(Roles = AppRoles.AllStaff)]
public class PatientsController : ImsControllerBase
{
    private readonly IPatientService _patients;
    public PatientsController(IPatientService patients) => _patients = patients;

    [HttpGet]
    public Task<List<PatientDto>> GetAll(string? search) => _patients.GetAllAsync(search);

    [HttpGet("count")]
    public Task<int> Count() => _patients.CountAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PatientDto>> Get(int id) =>
        await _patients.GetByIdAsync(id) is { } p ? p : NotFound();

    [HttpPost]
    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public async Task<ActionResult<PatientDto>> Create(PatientDto dto)
    {
        var (created, error) = await _patients.CreateAsync(dto);
        if (error is not null) return BadRequest(error);
        return CreatedAtAction(nameof(Get), new { id = created!.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrator,Doctor,Nurse")]
    public async Task<IActionResult> Update(int id, PatientDto dto) =>
        await _patients.UpdateAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        var (found, error) = await _patients.DeleteAsync(id);
        if (!found) return NotFound();
        return error is null ? NoContent() : Conflict(error);
    }
}
