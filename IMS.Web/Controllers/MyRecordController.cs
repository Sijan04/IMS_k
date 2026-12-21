using IMS.Shared;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// What a logged-in patient sees: only their own record and confirmed diagnoses.
[Authorize(Roles = AppRoles.Patient)]
public class MyRecordController : Controller
{
    private readonly ImsApiClient _api;
    public MyRecordController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index() =>
        await _api.GetMyHistoryAsync() is { } h ? View(h) : NotFound();

    public async Task<IActionResult> Image(int id) =>
        await _api.GetImageFileAsync(id, asPatient: true) is { } f ? File(f.Bytes, f.ContentType) : NotFound();
}
