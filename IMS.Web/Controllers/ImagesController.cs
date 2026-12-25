
using IMS.Shared;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.Web.Controllers;

[Authorize(Roles = AppRoles.AllStaff)]
public class ImagesController : Controller
{
    private readonly ImsApiClient _api;
    public ImagesController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(int? patientId, ImageType? type, int? diseaseId)
    {
        ViewData["PatientId"] = patientId;
        ViewData["Type"] = type;
        ViewData["DiseaseId"] = diseaseId;
        ViewData["Diseases"] = await _api.GetDiseasesAsync();
        return View(await _api.GetImagesAsync(patientId, type, diseaseId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var image = await _api.GetImageAsync(id);
        if (image is null) return NotFound();
        ViewData["DicomTags"] = image.IsDicom ? await _api.GetDicomTagsAsync(id) : new List<DicomTagDto>();
        return View(image);
    }

    public async Task<IActionResult> Preview(int id) =>
        await _api.GetImagePreviewAsync(id) is { } p ? File(p.Bytes, p.ContentType) : NotFound();

    public async Task<IActionResult> Download(int id)
    {
        var image = await _api.GetImageAsync(id);
        var file = image is null ? null : await _api.GetImageFileAsync(id);
        return file is null ? NotFound() : File(file.Value.Bytes, file.Value.ContentType, image!.FileName);
    }

    public async Task<IActionResult> File(int id) =>
        await _api.GetImageFileAsync(id) is { } f ? File(f.Bytes, f.ContentType) : NotFound();

    [Authorize(Roles = "Administrator,Technician,Radiologist,Doctor")]
    public async Task<IActionResult> Upload(int? patientId)
    {
        await FillPatientsAsync();
        return View(new ImageUploadDto { PatientId = patientId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Technician,Radiologist,Doctor")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Upload(ImageUploadDto meta, IFormFile? file)
    {
        if (file is null || file.Length == 0) ModelState.AddModelError("file", "Choose an image file.");
        if (!ModelState.IsValid)
        {
            await FillPatientsAsync();
            return View(meta);
        }

        try
        {
            await using var stream = file!.OpenReadStream();
            var created = await _api.UploadImageAsync(meta, stream, file.FileName, file.ContentType);
            TempData["Message"] = $"Image {created.Id} ({created.ImageType}, {created.Disease}) uploaded for {created.PatientName}. Status: {created.Status}.";
            return RedirectToAction(nameof(Index), new { patientId = created.PatientId });
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", ex.Message);
            await FillPatientsAsync();
            return View(meta);
        }
    }

    [Authorize(Roles = "Administrator,Radiologist")]
    public async Task<IActionResult> Delete(int id) =>
        await _api.GetImageAsync(id) is { } i ? View(i) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Radiologist")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _api.DeleteImageAsync(id);
        TempData["Message"] = "Image deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillPatientsAsync()
    {
        ViewData["Patients"] = (await _api.GetPatientsAsync())
            .Select(p => new SelectListItem($"{p.Id} - {p.FullName}", p.Id.ToString())).ToList();
        ViewData["Diseases"] = (await _api.GetDiseasesAsync())
            .Select(d => new SelectListItem(d.Name, d.Id.ToString())).ToList();
    }
}
