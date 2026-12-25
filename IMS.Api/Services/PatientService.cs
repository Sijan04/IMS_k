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
    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Patients.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (existing is null) return false;
        var files = existing.Images.Select(i => i.StoredFileName)
            .Concat(existing.Images.Where(i => i.PreviewFileName != null).Select(i => i.PreviewFileName!)).ToList();
        _db.Patients.Remove(existing);
        await _db.SaveChangesAsync();
        foreach (var f in files) _storage.Delete(f);
        return true;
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
