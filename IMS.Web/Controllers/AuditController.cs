using IMS.Shared;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// Audit trail: who accessed what and when (administrators only).
[Authorize(Roles = AppRoles.Administrator)]
public class AuditController : Controller
{
    private readonly ImsApiClient _api;
    public AuditController(ImsApiClient api) => _api = api;

    public async Task<IActionResult> Index(string? username, string? path)
    {
        ViewData["Username"] = username;
        ViewData["Path"] = path;
        return View(await _api.GetAuditAsync(username, path));
    }
}
