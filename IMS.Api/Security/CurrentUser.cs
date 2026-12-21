using System.Security.Claims;
using IMS.Shared;

namespace IMS.Api.Security;

// Who is calling the API right now (read from the JWT token's claims).
public interface ICurrentUser
{
    string? Username { get; }
    string? Role { get; }
    int? StaffId { get; }
    int? PatientId { get; }
    bool IsPatient { get; }
}

public class CurrentUser : ICurrentUser
{
    public const string StaffIdClaim = "staff_id";
    public const string PatientIdClaim = "patient_id";

    private readonly IHttpContextAccessor _http;
    public CurrentUser(IHttpContextAccessor http) => _http = http;

    private ClaimsPrincipal? User => _http.HttpContext?.User;

    public string? Username => User?.Identity?.Name;
    public string? Role => User?.FindFirstValue(ClaimTypes.Role);
    public int? StaffId => int.TryParse(User?.FindFirstValue(StaffIdClaim), out var id) ? id : null;
    public int? PatientId => int.TryParse(User?.FindFirstValue(PatientIdClaim), out var id) ? id : null;
    public bool IsPatient => Role == AppRoles.Patient;
}
