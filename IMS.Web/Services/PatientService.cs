using IMS.Web.Data;
using IMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Web.Services;

// EF Core implementation of IPatientService backed by SQL Server.
public class PatientService : IPatientService
{
    private readonly ImsDbContext _db;

    public PatientService(ImsDbContext db) => _db = db;

    // Patients are listed newest first (ordered by registration date).
    public Task<List<Patient>> GetAllAsync(string? search = null)
    {
        var query = _db.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.FullName.Contains(search));
        return query.OrderByDescending(p => p.CreatedAt).ToListAsync();
    }

    public Task<Patient?> GetByIdAsync(int id) =>
        _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    public async Task CreateAsync(Patient patient)
    {
        patient.CreatedAt = DateTime.UtcNow;
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Patient patient)
    {
        var existing = await _db.Patients.FindAsync(patient.Id);
        if (existing is null) return false;

        existing.FullName = patient.FullName;
        existing.Address = patient.Address;
        existing.DateOfBirth = patient.DateOfBirth;
        existing.Phone = patient.Phone;
        existing.Conditions = patient.Conditions;
        existing.Diagnosis = patient.Diagnosis;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Patients.FindAsync(id);
        if (existing is null) return false;
        _db.Patients.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Patients.CountAsync();
}
