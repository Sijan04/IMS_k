// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using IMS.Api.Models;
using IMS.Shared;
using IMS.Shared.Dtos;

namespace IMS.Api.Services;

// Converts database entities to the DTOs that clients see (internal fields such as
// StoredFileName never leave the API).
public static class Mapping
{
    public static PatientDto ToDto(this Patient p) => new()
    {
        Id = p.Id, FullName = p.FullName, Address = p.Address, DateOfBirth = p.DateOfBirth,
        Phone = p.Phone, Conditions = p.Conditions, Diagnosis = p.Diagnosis, CreatedAt = p.CreatedAt
    };

    public static StaffDto ToDto(this Staff s) => new()
    {
        Id = s.Id, FullName = s.FullName, Role = s.Role, Department = s.Department,
        Email = s.Email, Phone = s.Phone, CreatedAt = s.CreatedAt
    };

    public static ImageDto ToDto(this MedicalImage i) => new()
    {
        Id = i.Id, PatientId = i.PatientId, PatientName = i.Patient?.FullName,
        ImageType = i.ImageType, DiseaseId = i.DiseaseId, Disease = i.Disease?.Name ?? "", Description = i.Description,
        FileName = i.FileName, ContentType = i.ContentType, SizeBytes = i.SizeBytes, UploadedAt = i.UploadedAt,
        IsDicom = i.IsDicom, DicomModality = i.DicomModality, BodyPart = i.BodyPart,
        StudyDescription = i.StudyDescription, StudyDate = i.StudyDate,
        PixelWidth = i.PixelWidth, PixelHeight = i.PixelHeight,
        HasPreview = i.IsDicom ? i.PreviewFileName != null : IsBrowserImage(i.ContentType)
    };

    public static WorkflowTaskDto ToDto(this WorkflowTask t) => new()
    {
        Id = t.Id, PatientId = t.PatientId, PatientName = t.Patient?.FullName,
        StaffId = t.StaffId, StaffName = t.Staff?.FullName, ImageId = t.ImageId,
        Title = t.Title, Notes = t.Notes, Cost = t.Cost, State = t.State,
        CreatedAt = t.CreatedAt, CompletedAt = t.CompletedAt
    };

    public static DiagnosticReportDto ToDto(this DiagnosticReport r) => new()
    {
        Id = r.Id, PatientId = r.PatientId, PatientName = r.Patient?.FullName,
        ImageId = r.ImageId,
        ImageLabel = r.Image is null ? null : $"#{r.Image.Id} {r.Image.ImageType} - {r.Image.Disease?.Name}",
        AuthorStaffId = r.AuthorStaffId, AuthorName = r.Author?.FullName,
        Findings = r.Findings, Conclusion = r.Conclusion, Status = r.Status,
        CreatedAt = r.CreatedAt, UpdatedAt = r.UpdatedAt,
        ConfirmedByStaffId = r.ConfirmedByStaffId, ConfirmedByName = r.ConfirmedBy?.FullName, ConfirmedAt = r.ConfirmedAt
    };

    // Image workflow status from its reports: none -> Uploaded, draft -> Reported, confirmed -> Diagnosed.
    public static ImageStatus StatusFrom(IEnumerable<ReportStatus> reportStatuses)
    {
        var list = reportStatuses.ToList();
        if (list.Contains(ReportStatus.Confirmed)) return ImageStatus.Diagnosed;
        return list.Count > 0 ? ImageStatus.Reported : ImageStatus.Uploaded;
    }

    // Picture formats every browser can display directly.
    public static bool IsBrowserImage(string contentType) =>
        contentType is "image/png" or "image/jpeg" or "image/gif" or "image/bmp" or "image/webp";
}
