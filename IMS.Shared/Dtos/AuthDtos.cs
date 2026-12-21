using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// Sent by a client to log in.
public class LoginRequestDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

// Returned after a successful login: the client sends Token as "Authorization: Bearer <token>".
public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int? StaffId { get; set; }
    public int? PatientId { get; set; }
}

// One line of the audit trail: who did what, from which client, and when.
public class AuditEntryDto
{
    public long Id { get; set; }
    public DateTime Time { get; set; }
    public string? Username { get; set; }
    public string? Role { get; set; }
    public string? Client { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int StatusCode { get; set; }
}
