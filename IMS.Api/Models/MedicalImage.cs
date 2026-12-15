using System.ComponentModel.DataAnnotations;
using IMS.Shared;

namespace IMS.Api.Models;

// A medical image belonging to a patient, classified by imaging type and disease.
// The file is kept on disk; this row stores its metadata.
public class MedicalImage
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public ImageType ImageType { get; set; }

    [Required, StringLength(100)]
    public string Disease { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, StringLength(255)]
    public string FileName { get; set; } = string.Empty;      // original name shown to users

    [Required, StringLength(255)]
    public string StoredFileName { get; set; } = string.Empty; // unique name on disk

    [Required, StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
