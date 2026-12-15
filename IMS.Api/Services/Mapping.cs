using IMS.Api.Models;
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
        ImageType = i.ImageType, Disease = i.Disease, Description = i.Description,
        FileName = i.FileName, ContentType = i.ContentType, SizeBytes = i.SizeBytes, UploadedAt = i.UploadedAt
    };

    public static WorkflowTaskDto ToDto(this WorkflowTask t) => new()
    {
        Id = t.Id, PatientId = t.PatientId, PatientName = t.Patient?.FullName,
        StaffId = t.StaffId, StaffName = t.Staff?.FullName, ImageId = t.ImageId,
        Title = t.Title, Notes = t.Notes, Cost = t.Cost, State = t.State,
        CreatedAt = t.CreatedAt, CompletedAt = t.CompletedAt
    };
}
