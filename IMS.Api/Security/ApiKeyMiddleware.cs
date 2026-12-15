namespace IMS.Api.Security;

// Privacy: every request to /api must carry a known client key in the "X-Api-Key" header.
// Each client (web app, console app, ...) gets its own key, configured under "ApiKeys".
public class ApiKeyMiddleware
{
    public const string HeaderName = "X-Api-Key";
    private readonly RequestDelegate _next;

    public ApiKeyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IConfiguration config, ILogger<ApiKeyMiddleware> logger)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);   // Swagger UI and health check are open
            return;
        }

        var keys = config.GetSection("ApiKeys").GetChildren()
            .Where(k => !string.IsNullOrEmpty(k.Value))
            .ToDictionary(k => k.Value!, k => k.Key);

        if (!context.Request.Headers.TryGetValue(HeaderName, out var supplied) ||
            !keys.TryGetValue(supplied.ToString(), out var clientName))
        {
            logger.LogWarning("Rejected {Method} {Path}: missing or invalid API key", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "A valid X-Api-Key header is required." });
            return;
        }

        context.Items["ClientName"] = clientName;
        logger.LogInformation("{Client} -> {Method} {Path}", clientName, context.Request.Method, context.Request.Path);
        await _next(context);
    }
}
