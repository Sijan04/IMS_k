using System.Globalization;
using IMS.Web.Services;

// Show money as pounds (£) and UK dates.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);

// IMS.Web is a client of IMS.Api: no database here, every action calls the API.
builder.Services.AddControllersWithViews(o => o.Filters.Add<ApiErrorFilter>());

builder.Services.AddHttpClient<ImsApiClient>(client =>
{
    var api = builder.Configuration.GetSection("ImsApi");
    client.BaseAddress = new Uri(api["BaseUrl"] ?? "http://localhost:5100/");
    client.DefaultRequestHeaders.Add("X-Api-Key", api["ApiKey"] ?? "");
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
