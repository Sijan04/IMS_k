using IMS.Shared;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// The disease list: everyone on staff can view it, administrators can add/remove entries.
[Authorize(Roles = AppRoles.AllStaff)]
public class DiseasesController : Controller
{
    private readonly ImsApiClient _api;
    public DiseasesController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index() => View(await _api.GetDiseasesAsync());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create(DiseaseDto disease)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(disease.Name)) throw new ApiException(System.Net.HttpStatusCode.BadRequest, "Enter a name.");
            var created = await _api.CreateDiseaseAsync(disease);
            TempData["Message"] = $"'{created.Name}' added to the disease list.";
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _api.DeleteDiseaseAsync(id);
            TempData["Message"] = "Disease removed from the list.";
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
