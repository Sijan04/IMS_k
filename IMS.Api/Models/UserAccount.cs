using System.ComponentModel.DataAnnotations;

namespace IMS.Api.Models;

public class UserAccount
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Role { get; set; } = string.Empty;

    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }

    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}
