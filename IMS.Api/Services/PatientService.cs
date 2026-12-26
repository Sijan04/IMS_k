// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

// EF Core implementation of IPatientService backed by SQL Server.
public class PatientService : IPatientService
{
    private readonly ImsDbContext _db;
    private readonly IImageStorage _storage;
    private readonly IAuthService _auth;

    public PatientService(ImsDbContext db, IImageStorage storage, IAuthService auth)
    {
        _db = db;
        _storage = storage;
        _auth = auth;
    }

    // Patients are listed newest first (ordered by registration date).
    public async Task<List<PatientDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.FullName.Contains(search) || p.Id.ToString() == search);
        var list = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return list.Select(p => p.ToDto()).ToList();
    }

    public async Task<PatientDto?> GetByIdAsync(int id)
    {
        var dto = (await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id))?.ToDto();
        if (dto is not null)
            dto.Username = await _db.Accounts.Where(a => a.PatientId == id).Select(a => a.Username).FirstOrDefaultAsync();
        return dto;
    }

    // Creates the patient and, if a username was given, a Patient login so they can see their own history.
    public async Task<(PatientDto? Patient, string? Error)> CreateAsync(PatientDto dto)
    {
        var wantsLogin = !string.IsNullOrWhiteSpace(dto.Username);
        if (wantsLogin && string.IsNullOrEmpty(dto.Password)) return (null, "Enter a password for the login.");
        if (wantsLogin && await _auth.UsernameExistsAsync(dto.Username!)) return (null, $"Username '{dto.Username}' is already taken.");

        var patient = new Patient { CreatedAt = DateTime.UtcNow };
        Copy(dto, patient);
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        if (wantsLogin)
        {
            var error = await _auth.CreateAccountAsync(dto.Username!, dto.Password!, AppRoles.Patient, null, patient.Id);
            if (error is not null) return (null, error);
        }
        var result = patient.ToDto();
        result.Username = wantsLogin ? dto.Username!.Trim() : null;
        return (result, null);
    }

    public async Task<bool> UpdateAsync(int id, PatientDto dto)
    {
        var existing = await _db.Patients.FindAsync(id);
        if (existing is null) return false;
        Copy(dto, existing);
        await _db.SaveChangesAsync();
        return true;
    }

    // Deletes the patient; their images and tasks are removed by cascade, and image files from disk.
    // Nothing is deleted while a task or diagnostic report still points at one of the patient's images:
    // the database forbids it (FK_Tasks_Images_ImageId / FK_DiagnosticReports_Images_ImageId), so we
    // explain which images are linked instead of failing with a database error.
    public async Task<(bool Found, string? Error)> DeleteAsync(int id)
    {
        var existing = await _db.Patients.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (existing is null) return (false, null);

        var imageIds = existing.Images.Select(i => i.Id).ToList();
        var taskLinks = await _db.Tasks.Where(t => t.ImageId != null && imageIds.Contains(t.ImageId.Value))
            .GroupBy(t => t.ImageId!.Value).Select(g => new { ImageId = g.Key, Count = g.Count() }).ToListAsync();
        var reportLinks = await _db.DiagnosticReports.Where(r => r.ImageId != null && imageIds.Contains(r.ImageId.Value))
            .GroupBy(r => r.ImageId!.Value).Select(g => new { ImageId = g.Key, Count = g.Count() }).ToListAsync();
        var blocked = taskLinks.Select(t => t.ImageId).Union(reportLinks.Select(r => r.ImageId)).OrderBy(x => x).ToList();
        if (blocked.Count > 0)
        {
            var parts = blocked.Select(imageId =>
            {
                var tasks = taskLinks.FirstOrDefault(t => t.ImageId == imageId)?.Count ?? 0;
                var reports = reportLinks.FirstOrDefault(r => r.ImageId == imageId)?.Count ?? 0;
                var links = new List<string>();
                if (tasks > 0) links.Add($"{tasks} task{(tasks == 1 ? "" : "s")}");
                if (reports > 0) links.Add($"{reports} diagnostic report{(reports == 1 ? "" : "s")}");
                return $"image #{imageId} ({string.Join(" and ", links)})";
            });
            return (true, $"This patient cannot be deleted yet, because these images are still linked: {string.Join("; ", parts)}. " +
                          "Delete those images first (deleting an image keeps its tasks and reports, it only unlinks them), then delete the patient.");
        }
        var files = existing.Images.Select(i => i.StoredFileName)
            .Concat(existing.Images.Where(i => i.PreviewFileName != null).Select(i => i.PreviewFileName!)).ToList();
        _db.Patients.Remove(existing);
        await _db.SaveChangesAsync();
        foreach (var f in files) _storage.Delete(f);
        return (true, null);
    }

    public Task<int> CountAsync() => _db.Patients.CountAsync();

    private static void Copy(PatientDto from, Patient to)
    {
        to.FullName = from.FullName;
        to.Address = from.Address;
        to.DateOfBirth = from.DateOfBirth;
        to.Phone = from.Phone;
        to.Conditions = from.Conditions;
        to.Diagnosis = from.Diagnosis;
    }
}
