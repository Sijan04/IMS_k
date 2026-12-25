// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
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

    public int DiseaseId { get; set; }
    public Disease? Disease { get; set; }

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

    // ---- DICOM details (only filled for .dcm files). Patient-identifying tags are removed
    //      from the stored file; the IMS patient record is the single source of identity.
    public bool IsDicom { get; set; }

    [StringLength(16)]
    public string? DicomModality { get; set; }      // e.g. MR, CT, CR, DX

    [StringLength(64)]
    public string? BodyPart { get; set; }

    [StringLength(128)]
    public string? StudyDescription { get; set; }

    public DateTime? StudyDate { get; set; }
    public int? PixelWidth { get; set; }
    public int? PixelHeight { get; set; }

    [StringLength(255)]
    public string? PreviewFileName { get; set; }    // PNG rendered from the DICOM pixels
}
