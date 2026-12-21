using System.Security.Claims;
using IMS.Api.Data;
using IMS.Api.Models;

namespace IMS.Api.Security;

// Writes one AuditLog row for every /api request (after it has run), recording the user,
// their role, the client application, the URL and the result code. Passwords are never logged
// because only the URL is stored, not the request body.
public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    public AuditMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ImsDbContext db, ILogger<AuditMiddleware> logger)
    {
        await _next(context);

        if (!context.Request.Path.StartsWithSegments("/api")) return;
        try
        {
            var path = context.Request.Path + context.Request.QueryString;
            db.AuditLogs.Add(new AuditLog
            {
                Time = DateTime.UtcNow,
                Username = context.User.Identity?.Name,
                Role = context.User.FindFirstValue(ClaimTypes.Role),
                Client = context.Items["ClientName"] as string,
                Method = context.Request.Method,
                Path = path.Length > 400 ? path[..400] : path,
                StatusCode = context.Response.StatusCode
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not write audit log");
        }
    }
}
