using System.ComponentModel.DataAnnotations;
using IMS.Shared;

namespace IMS.Api.Models;

// A member of medical staff (doctor, radiologist, nurse, ...).
public class Staff
{
    public int Id { get; set; }   // numeric staff ID

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public StaffRole Role { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<WorkflowTask> Tasks { get; set; } = new();
}
