using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

// EF Core implementation of IPatientService backed by SQL Server.
public class PatientService : IPatientService
{
    private readonly ImsDbContext _db;
    private readonly IImageStorage _storage;

    public PatientService(ImsDbContext db, IImageStorage storage)
    {
        _db = db;
        _storage = storage;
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

    public async Task<PatientDto?> GetByIdAsync(int id) =>
        (await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id))?.ToDto();

    public async Task<PatientDto> CreateAsync(PatientDto dto)
    {
        var patient = new Patient { CreatedAt = DateTime.UtcNow };
        Copy(dto, patient);
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();
        return patient.ToDto();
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
        var files = existing.Images.Select(i => i.StoredFileName).ToList();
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
