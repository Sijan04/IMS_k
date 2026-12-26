using System.ComponentModel.DataAnnotations;

namespace IMS.Api.Models;

public class Disease
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public List<MedicalImage> Images { get; set; } = new();
}
