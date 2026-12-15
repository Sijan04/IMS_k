using IMS.Api.Services;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patients;
    public PatientsController(IPatientService patients) => _patients = patients;

    // GET api/patients?search=...
    [HttpGet]
    public Task<List<PatientDto>> GetAll(string? search) => _patients.GetAllAsync(search);

    // GET api/patients/count
    [HttpGet("count")]
    public Task<int> Count() => _patients.CountAsync();

    // GET api/patients/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PatientDto>> Get(int id) =>
        await _patients.GetByIdAsync(id) is { } p ? p : NotFound();

    // POST api/patients
    [HttpPost]
    public async Task<ActionResult<PatientDto>> Create(PatientDto dto)
    {
        var created = await _patients.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    // PUT api/patients/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PatientDto dto) =>
        await _patients.UpdateAsync(id, dto) ? NoContent() : NotFound();

    // DELETE api/patients/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await _patients.DeleteAsync(id) ? NoContent() : NotFound();
}
