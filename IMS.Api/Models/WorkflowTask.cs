using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IMS.Shared;

namespace IMS.Api.Models;

// A time-stamped, costed step in a patient's workflow.
public class WorkflowTask
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }

    public int? ImageId { get; set; }
    public MedicalImage? Image { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Cost { get; set; }

    public TaskState State { get; set; } = TaskState.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
