using System.ComponentModel.DataAnnotations;

namespace IMS.Api.Models;

// One row per API request: who, which client, what, when, result. Supports confidentiality checks.
public class AuditLog
{
    public long Id { get; set; }
    public DateTime Time { get; set; } = DateTime.UtcNow;

    [StringLength(50)] public string? Username { get; set; }
    [StringLength(30)] public string? Role { get; set; }
    [StringLength(50)] public string? Client { get; set; }
    [Required, StringLength(10)] public string Method { get; set; } = string.Empty;
    [Required, StringLength(400)] public string Path { get; set; } = string.Empty;
    public int StatusCode { get; set; }
}
