using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController : ControllerBase
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".dcm", ".tif", ".tiff" };
    private const long MaxBytes = 20 * 1024 * 1024; // 20 MB

    private readonly IImageService _images;
    public ImagesController(IImageService images) => _images = images;

    // GET api/images?patientId=1&type=MRI&disease=tumour
    [HttpGet]
    public Task<List<ImageDto>> Search(int? patientId, ImageType? type, string? disease) =>
        _images.SearchAsync(patientId, type, disease);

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

    // POST api/images  (multipart/form-data: file + PatientId, ImageType, Disease, Description)
    [HttpPost]
    [RequestSizeLimit(MaxBytes)]
    public async Task<ActionResult<ImageDto>> Upload([FromForm] ImageUploadDto meta, IFormFile file)
    {
        if (file is null || file.Length == 0) return BadRequest("An image file is required.");
        if (file.Length > MaxBytes) return BadRequest("File is larger than 20 MB.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return BadRequest($"File type {ext} is not allowed.");

        await using var stream = file.OpenReadStream();
        var created = await _images.UploadAsync(meta, stream, file.FileName,
            string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType, file.Length);
        if (created is null) return BadRequest($"Patient {meta.PatientId} does not exist.");
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await _images.DeleteAsync(id) ? NoContent() : NotFound();
}
