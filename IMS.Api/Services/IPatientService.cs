// AI-generated change (Claude, Anthropic): clear message when linked records block a delete. Not part of the CI7250 submission.
using IMS.Shared.Dtos;

namespace IMS.Api.Services;

// Service contract for patient operations; controllers depend on this interface, not on the database.
public interface IPatientService
{
    Task<List<PatientDto>> GetAllAsync(string? search = null);
    Task<PatientDto?> GetByIdAsync(int id);
    Task<(PatientDto? Patient, string? Error)> CreateAsync(PatientDto patient);
    Task<bool> UpdateAsync(int id, PatientDto patient);
    // Found = false when the patient does not exist; Error is set when linked records block the delete.
    Task<(bool Found, string? Error)> DeleteAsync(int id);
    Task<int> CountAsync();
}
