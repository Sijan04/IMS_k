using IMS.Shared.Dtos;

namespace IMS.Api.Services;

// Service contract for patient operations; controllers depend on this interface, not on the database.
public interface IPatientService
{
    Task<List<PatientDto>> GetAllAsync(string? search = null);
    Task<PatientDto?> GetByIdAsync(int id);
    Task<(PatientDto? Patient, string? Error)> CreateAsync(PatientDto patient);
    Task<bool> UpdateAsync(int id, PatientDto patient);
    Task<(bool Found, string? Error)> DeleteAsync(int id);
    Task<int> CountAsync();
}
