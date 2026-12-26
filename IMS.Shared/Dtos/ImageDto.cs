using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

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

    public ImageStatus Status { get; set; } = ImageStatus.Uploaded;

    [Display(Name = "File name")]
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    [Display(Name = "Size (bytes)")]
    public long SizeBytes { get; set; }

    [Display(Name = "Uploaded at")]
    public DateTime UploadedAt { get; set; }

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

    public bool HasPreview { get; set; }
}

public class DicomTagDto
{
    public string Tag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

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
