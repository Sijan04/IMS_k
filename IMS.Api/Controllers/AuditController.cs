using IMS.Api.Services;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

// Audit trail of every API call (administrators only).
[Route("api/audit")]
[Authorize(Roles = AppRoles.Administrator)]
public class AuditController : ImsControllerBase
{
    private readonly IAuditService _audit;
    public AuditController(IAuditService audit) => _audit = audit;

    // GET api/audit?username=doctor&path=/api/patients/3&take=200
    [HttpGet]
    public Task<List<AuditEntryDto>> Search(string? username, string? path, int take = 200) =>
        _audit.SearchAsync(username, path, take);
}
