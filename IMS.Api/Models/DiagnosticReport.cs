using System.ComponentModel.DataAnnotations;
using IMS.Shared;

namespace IMS.Api.Models;

// Diagnosis for a patient (optionally about one image). Draft -> Confirmed.
public class DiagnosticReport
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public int? ImageId { get; set; }
    public MedicalImage? Image { get; set; }

    public int AuthorStaffId { get; set; }
    public Staff? Author { get; set; }

    [Required, StringLength(4000)]
    public string Findings { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Conclusion { get; set; } = string.Empty;

    public ReportStatus Status { get; set; } = ReportStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int? ConfirmedByStaffId { get; set; }
    public Staff? ConfirmedBy { get; set; }
    public DateTime? ConfirmedAt { get; set; }
}
