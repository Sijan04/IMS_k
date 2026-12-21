using System.Security.Claims;
using IMS.Shared.Dtos;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Web.Controllers;

// Login / logout. The password is checked by the API; this site only keeps the returned token.
[AllowAnonymous]
public class AccountController : Controller
{
    private readonly ImsApiClient _api;
    public AccountController(ImsApiClient api) => _api = api;

    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginRequestDto());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequestDto model, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var result = await _api.LoginAsync(model);
        if (result is null)
        {
            ModelState.AddModelError("", "Wrong username or password.");
            return View(model);
        }

        // Keep who the user is, their role and their API token in the (encrypted) login cookie.
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, result.Username),
            new(ClaimTypes.Role, result.Role),
            new("display_name", result.DisplayName),
            new(BearerTokenHandler.TokenClaim, result.Token)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity),
            new AuthenticationProperties { ExpiresUtc = result.ExpiresAt, IsPersistent = false });

        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();
}
