// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/images")]
[Authorize(Roles = AppRoles.AllStaff)]
public class ImagesController : ImsControllerBase
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".dcm", ".tif", ".tiff" };
    private const long MaxBytes = 20 * 1024 * 1024; // 20 MB

    private readonly IImageService _images;
    public ImagesController(IImageService images) => _images = images;

    // GET api/images?patientId=1&type=MRI&diseaseId=2   (or &disease=cancer to match by name)
    [HttpGet]
    public Task<List<ImageDto>> Search(int? patientId, ImageType? type, int? diseaseId, string? disease) =>
        _images.SearchAsync(patientId, type, diseaseId, disease);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ImageDto>> Get(int id) =>
        await _images.GetByIdAsync(id) is { } i ? i : NotFound();

    // GET api/images/5/file  -> the image bytes
    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id)
    {
        var file = await _images.OpenFileAsync(id);
        return file is null ? NotFound() : File(file.Value.Content, file.Value.ContentType, file.Value.FileName);
    }

    // GET api/images/5/preview  -> PNG/JPEG the browser can show (rendered from DICOM when needed)
    [HttpGet("{id:int}/preview")]
    public async Task<IActionResult> Preview(int id)
    {
        var preview = await _images.OpenPreviewAsync(id);
        return preview is null ? NotFound() : File(preview.Value.Content, preview.Value.ContentType);
    }

    // GET api/images/5/dicom-tags  -> non-identifying DICOM tags of the stored (de-identified) file
    [HttpGet("{id:int}/dicom-tags")]
    public async Task<ActionResult<List<DicomTagDto>>> DicomTags(int id) =>
        await _images.GetDicomTagsAsync(id) is { } tags ? tags : NotFound();

    // POST api/images  (multipart/form-data: file + PatientId, ImageType, DiseaseId, Description)
    [HttpPost]
    [Authorize(Roles = "Administrator,Technician,Radiologist,Doctor")]
    [RequestSizeLimit(MaxBytes)]
    public async Task<ActionResult<ImageDto>> Upload([FromForm] ImageUploadDto meta, IFormFile file)
    {
        if (file is null || file.Length == 0) return BadRequest("An image file is required.");
        if (file.Length > MaxBytes) return BadRequest("File is larger than 20 MB.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return BadRequest($"File type {ext} is not allowed.");

        await using var stream = file.OpenReadStream();
        var (created, error) = await _images.UploadAsync(meta, stream, file.FileName,
            string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType, file.Length);
        if (error is not null) return BadRequest(error);
        return CreatedAtAction(nameof(Get), new { id = created!.Id }, created);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator,Radiologist")]
    public async Task<IActionResult> Delete(int id) =>
        await _images.DeleteAsync(id) ? NoContent() : NotFound();
}
