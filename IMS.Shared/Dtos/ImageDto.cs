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

    public string Disease { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Display(Name = "File name")]
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    [Display(Name = "Size (bytes)")]
    public long SizeBytes { get; set; }

    [Display(Name = "Uploaded at")]
    public DateTime UploadedAt { get; set; }
}

// Fields a client sends together with the image file when uploading.
public class ImageUploadDto
{
    [Required, Display(Name = "Patient ID")]
    public int PatientId { get; set; }

    [Required, Display(Name = "Type")]
    public ImageType ImageType { get; set; } = ImageType.XRay;

    [Required, StringLength(100)]
    public string Disease { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}
