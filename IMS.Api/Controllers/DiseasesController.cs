using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

// The fixed disease list used to classify images.
[Route("api/diseases")]
public class DiseasesController : ImsControllerBase
{
    private readonly IDiseaseService _diseases;
    public DiseasesController(IDiseaseService diseases) => _diseases = diseases;

    [HttpGet]
    public Task<List<DiseaseDto>> GetAll() => _diseases.GetAllAsync();

    [HttpPost]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<ActionResult<DiseaseDto>> Create(DiseaseDto dto)
    {
        var (created, error) = await _diseases.CreateAsync(dto);
        return error is null ? created! : BadRequest(error);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        var (found, error) = await _diseases.DeleteAsync(id);
        if (!found) return NotFound();
        return error is null ? NoContent() : BadRequest(error);
    }
}
