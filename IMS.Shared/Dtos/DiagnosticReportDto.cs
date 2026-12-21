using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// A diagnostic report written by a radiologist/doctor and confirmed by a doctor.
public class DiagnosticReportDto
{
    [Display(Name = "Report ID")]
    public int Id { get; set; }

    [Display(Name = "Patient ID")]
    public int PatientId { get; set; }
    public string? PatientName { get; set; }

    [Display(Name = "Image ID")]
    public int? ImageId { get; set; }
    public string? ImageLabel { get; set; }

    public int AuthorStaffId { get; set; }
    [Display(Name = "Written by")]
    public string? AuthorName { get; set; }

    public string Findings { get; set; } = string.Empty;
    public string Conclusion { get; set; } = string.Empty;

    public ReportStatus Status { get; set; }

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }
    [Display(Name = "Last changed")]
    public DateTime UpdatedAt { get; set; }

    public int? ConfirmedByStaffId { get; set; }
    [Display(Name = "Confirmed by")]
    public string? ConfirmedByName { get; set; }
    [Display(Name = "Confirmed at")]
    public DateTime? ConfirmedAt { get; set; }
}

// Fields a clinician fills in to create or edit a draft report.
public class DiagnosticReportEditDto
{
    [Required, Display(Name = "Patient ID")]
    public int PatientId { get; set; }

    [Display(Name = "Image ID")]
    public int? ImageId { get; set; }

    [Required, StringLength(4000)]
    public string Findings { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    [Display(Name = "Conclusion / diagnosis")]
    public string Conclusion { get; set; } = string.Empty;
}
