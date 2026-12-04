using IMS.Web.Models;

namespace IMS.Web.Services;

// Service contract for patient operations; controllers depend on this interface, not on the database.
public interface IPatientService
{
    Task<List<Patient>> GetAllAsync(string? search = null);
    Task<Patient?> GetByIdAsync(int id);
    Task CreateAsync(Patient patient);
    Task<bool> UpdateAsync(Patient patient);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
}
