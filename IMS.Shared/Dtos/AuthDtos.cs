// AI-generated change (Claude, Anthropic): audit log removed. Not part of the CI7250 submission.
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

