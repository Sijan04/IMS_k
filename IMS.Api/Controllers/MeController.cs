using IMS.Api.Security;
using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

[Route("api/me")]
[Authorize(Roles = AppRoles.Patient)]
public class MeController : ImsControllerBase
{
    private readonly IReportService _reports;
    private readonly IImageService _images;
    private readonly ICurrentUser _user;

    public MeController(IReportService reports, IImageService images, ICurrentUser user)
    {
        _reports = reports;
        _images = images;
        _user = user;
    }

    [HttpGet("history")]
    public async Task<ActionResult<PatientHistoryDto>> History()
    {
        if (_user.PatientId is not int id || await _reports.GetPatientHistoryAsync(id) is not { } history)
            return NotFound();
        history.Reports = history.Reports.Where(r => r.Status == ReportStatus.Confirmed).ToList();
        return history;
    }

    [HttpGet("images/{id:int}/file")]
    public async Task<IActionResult> ImageFile(int id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image is null || image.PatientId != _user.PatientId) return NotFound();
        var file = await _images.OpenFileAsync(id);
        return file is null ? NotFound() : File(file.Value.Content, file.Value.ContentType, file.Value.FileName);
    }

    [HttpGet("images/{id:int}/preview")]
    public async Task<IActionResult> ImagePreview(int id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image is null || image.PatientId != _user.PatientId) return NotFound();
        var preview = await _images.OpenPreviewAsync(id);
        return preview is null ? NotFound() : File(preview.Value.Content, preview.Value.ContentType);
    }
}
