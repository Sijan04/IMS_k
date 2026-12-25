// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

// Metadata of a stored medical image (the file itself is downloaded separately).
public class ImageDto
{
    [Display(Name = "Image ID")]
    public int Id { get; set; }

    [Display(Name = "Patient ID")]
    public int PatientId { get; set; }

    [Display(Name = "Patient")]
    public string? PatientName { get; set; }

    [Display(Name = "Type")]
    public ImageType ImageType { get; set; }

    [Display(Name = "Disease ID")]
    public int DiseaseId { get; set; }

    public string Disease { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Workflow position: Uploaded -> Reported (draft report) -> Diagnosed (confirmed report).
    public ImageStatus Status { get; set; } = ImageStatus.Uploaded;

    [Display(Name = "File name")]
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    [Display(Name = "Size (bytes)")]
    public long SizeBytes { get; set; }

    [Display(Name = "Uploaded at")]
    public DateTime UploadedAt { get; set; }

    // DICOM details (null for ordinary picture files)
    public bool IsDicom { get; set; }
    [Display(Name = "DICOM modality")]
    public string? DicomModality { get; set; }
    [Display(Name = "Body part")]
    public string? BodyPart { get; set; }
    [Display(Name = "Study")]
    public string? StudyDescription { get; set; }
    [Display(Name = "Study date")]
    public DateTime? StudyDate { get; set; }
    public int? PixelWidth { get; set; }
    public int? PixelHeight { get; set; }

    // True when the browser can show a picture of this image (PNG/JPEG file, or a rendered DICOM).
    public bool HasPreview { get; set; }
}

// One DICOM tag shown to users (patient-identifying tags are never included).
public class DicomTagDto
{
    public string Tag { get; set; } = string.Empty;    // e.g. (0008,0060)
    public string Name { get; set; } = string.Empty;   // e.g. Modality
    public string Value { get; set; } = string.Empty;
}

// Fields a client sends together with the image file when uploading.
public class ImageUploadDto
{
    [Required, Display(Name = "Patient ID")]
    public int PatientId { get; set; }

    [Required, Display(Name = "Type")]
    public ImageType ImageType { get; set; } = ImageType.XRay;

    [Required, Range(1, int.MaxValue, ErrorMessage = "Choose a disease."), Display(Name = "Disease")]
    public int DiseaseId { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}
