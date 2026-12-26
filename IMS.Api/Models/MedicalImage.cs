using System.ComponentModel.DataAnnotations;
using IMS.Shared;

namespace IMS.Api.Models;

public class MedicalImage
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    public ImageType ImageType { get; set; }

    public int DiseaseId { get; set; }
    public Disease? Disease { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public bool IsDicom { get; set; }

    [StringLength(16)]
    public string? DicomModality { get; set; }

    [StringLength(64)]
    public string? BodyPart { get; set; }

    [StringLength(128)]
    public string? StudyDescription { get; set; }

    public DateTime? StudyDate { get; set; }
    public int? PixelWidth { get; set; }
    public int? PixelHeight { get; set; }

    [StringLength(255)]
    public string? PreviewFileName { get; set; }
}
