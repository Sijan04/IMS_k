using System.ComponentModel.DataAnnotations;

namespace IMS.Shared.Dtos;

public class DiseaseDto
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    [Display(Name = "Images")]
    public int ImageCount { get; set; }
}
