using System.Globalization;
using IMS.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;

// Show money as pounds (£) and UK dates.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);

// IMS.Web is a client of IMS.Api: no database here, every action calls the API.
// Every page needs a logged-in user (except those marked [AllowAnonymous], e.g. the login page).
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<ApiErrorFilter>();
    o.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
});

// The user's login lives in an encrypted cookie that also holds their API token.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddHttpClient<ImsApiClient>(client =>
{
    var api = builder.Configuration.GetSection("ImsApi");
    client.BaseAddress = new Uri(api["BaseUrl"] ?? "http://localhost:5100/");
    client.DefaultRequestHeaders.Add("X-Api-Key", api["ApiKey"] ?? "");   // identifies this client application
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<BearerTokenHandler>();                             // identifies the user

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
