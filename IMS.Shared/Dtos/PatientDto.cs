using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// Patient data exchanged between the API and its clients.
public class PatientDto
{
    [Display(Name = "Patient ID")]
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Conditions { get; set; }

    [StringLength(1000)]
    public string? Diagnosis { get; set; }

    [Display(Name = "Registered on")]
    public DateTime CreatedAt { get; set; }

    // Optional login for this patient. Only used when creating; the password is never sent back.
    [StringLength(50)]
    [Display(Name = "Login username (optional)")]
    public string? Username { get; set; }

    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "Login password")]
    public string? Password { get; set; }
}
