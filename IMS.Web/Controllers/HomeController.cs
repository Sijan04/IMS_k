using System.Diagnostics;
using IMS.Web.Models;
using IMS.Web.Services;
using IMS.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly ImsApiClient _api;
    public HomeController(ImsApiClient api) => _api = api;

    // Dashboard: totals of patients, staff, images and cost, fetched from the API.
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Patient)) return RedirectToAction("Index", "MyRecord");
        return View(await _api.GetSummaryAsync());
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
