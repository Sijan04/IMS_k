using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// Medical staff account exchanged between the API and its clients.
public class StaffDto
{
    [Display(Name = "Staff ID")]
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public StaffRole Role { get; set; } = StaffRole.Doctor;

    [StringLength(100)]
    public string? Department { get; set; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [Display(Name = "Joined on")]
    public DateTime CreatedAt { get; set; }
}
