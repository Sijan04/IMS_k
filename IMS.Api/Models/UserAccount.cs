using System.ComponentModel.DataAnnotations;

namespace IMS.Api.Models;

// A login. Linked to either a staff member or a patient (or neither, for the built-in admin).
public class UserAccount
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string PasswordHash { get; set; } = string.Empty;   // never the plain password

    [Required, StringLength(30)]
    public string Role { get; set; } = string.Empty;           // see IMS.Shared.AppRoles

    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }

    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}
