using IMS.Shared;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IMS.Web.Controllers;

// Medical images: upload, classify by type and disease, browse and view.
public class ImagesController : Controller
{
    private readonly ImsApiClient _api;
    public ImagesController(ImsApiClient api) => _api = api;

    // GET: /Images?patientId=1&type=MRI&disease=...
    public async Task<IActionResult> Index(int? patientId, ImageType? type, string? disease)
    {
        ViewData["PatientId"] = patientId;
        ViewData["Type"] = type;
        ViewData["Disease"] = disease;
        return View(await _api.GetImagesAsync(patientId, type, disease));
    }

    public async Task<IActionResult> Details(int id) =>
        await _api.GetImageAsync(id) is { } i ? View(i) : NotFound();

    // The <img> tag points here; the web server fetches the bytes from the API with its key.
    public async Task<IActionResult> File(int id) =>
        await _api.GetImageFileAsync(id) is { } f ? File(f.Bytes, f.ContentType) : NotFound();

    public async Task<IActionResult> Upload(int? patientId)
    {
        await FillPatientsAsync();
        return View(new ImageUploadDto { PatientId = patientId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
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
            TempData["Message"] = $"Image {created.Id} ({created.ImageType}, {created.Disease}) uploaded for {created.PatientName}.";
            return RedirectToAction(nameof(Index), new { patientId = created.PatientId });
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", ex.Message);
            await FillPatientsAsync();
            return View(meta);
        }
    }

    public async Task<IActionResult> Delete(int id) =>
        await _api.GetImageAsync(id) is { } i ? View(i) : NotFound();

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _api.DeleteImageAsync(id);
        TempData["Message"] = "Image deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillPatientsAsync() =>
        ViewData["Patients"] = (await _api.GetPatientsAsync())
            .Select(p => new SelectListItem($"{p.Id} - {p.FullName}", p.Id.ToString())).ToList();
}
