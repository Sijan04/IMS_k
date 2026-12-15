using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// A time-stamped, costed step in a patient's workflow (e.g. "MRI scan", "Radiologist review").
public class WorkflowTaskDto
{
    [Display(Name = "Task ID")]
    public int Id { get; set; }

    [Required, Display(Name = "Patient ID")]
    public int PatientId { get; set; }

    [Display(Name = "Patient")]
    public string? PatientName { get; set; }

    [Display(Name = "Staff ID")]
    public int? StaffId { get; set; }

    [Display(Name = "Assigned to")]
    public string? StaffName { get; set; }

    [Display(Name = "Image ID")]
    public int? ImageId { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Range(0, 1_000_000)]
    [DataType(DataType.Currency)]
    public decimal Cost { get; set; }

    public TaskState State { get; set; } = TaskState.Pending;

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }

    [Display(Name = "Completed at")]
    public DateTime? CompletedAt { get; set; }
}
