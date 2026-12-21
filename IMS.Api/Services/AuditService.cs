using IMS.Api.Data;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IAuditService
{
    Task<List<AuditEntryDto>> SearchAsync(string? username, string? pathContains, int take);
}

// Read side of the audit trail (rows are written by AuditMiddleware).
public class AuditService : IAuditService
{
    private readonly ImsDbContext _db;
    public AuditService(ImsDbContext db) => _db = db;

    public Task<List<AuditEntryDto>> SearchAsync(string? username, string? pathContains, int take)
    {
        var query = _db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(username)) query = query.Where(a => a.Username == username);
        if (!string.IsNullOrWhiteSpace(pathContains)) query = query.Where(a => a.Path.Contains(pathContains));
        return query.OrderByDescending(a => a.Id).Take(Math.Clamp(take, 1, 1000))
            .Select(a => new AuditEntryDto
            {
                Id = a.Id, Time = a.Time, Username = a.Username, Role = a.Role, Client = a.Client,
                Method = a.Method, Path = a.Path, StatusCode = a.StatusCode
            }).ToListAsync();
    }
}
