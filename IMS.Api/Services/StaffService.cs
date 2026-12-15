using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IStaffService
{
    Task<List<StaffDto>> GetAllAsync(string? search = null);
    Task<StaffDto?> GetByIdAsync(int id);
    Task<StaffDto> CreateAsync(StaffDto staff);
    Task<bool> UpdateAsync(int id, StaffDto staff);
    Task<bool> DeleteAsync(int id);
}

// Medical staff accounts.
public class StaffService : IStaffService
{
    private readonly ImsDbContext _db;
    public StaffService(ImsDbContext db) => _db = db;

    public async Task<List<StaffDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Staff.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.FullName.Contains(search) || s.Id.ToString() == search);
        var list = await query.OrderBy(s => s.FullName).ToListAsync();
        return list.Select(s => s.ToDto()).ToList();
    }

    public async Task<StaffDto?> GetByIdAsync(int id) =>
        (await _db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id))?.ToDto();

    public async Task<StaffDto> CreateAsync(StaffDto dto)
    {
        var staff = new Staff { CreatedAt = DateTime.UtcNow };
        Copy(dto, staff);
        _db.Staff.Add(staff);
        await _db.SaveChangesAsync();
        return staff.ToDto();
    }

    public async Task<bool> UpdateAsync(int id, StaffDto dto)
    {
        var existing = await _db.Staff.FindAsync(id);
        if (existing is null) return false;
        Copy(dto, existing);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Staff.FindAsync(id);
        if (existing is null) return false;
        _db.Staff.Remove(existing);   // their tasks stay, unassigned (SetNull)
        await _db.SaveChangesAsync();
        return true;
    }

    private static void Copy(StaffDto from, Staff to)
    {
        to.FullName = from.FullName;
        to.Role = from.Role;
        to.Department = from.Department;
        to.Email = from.Email;
        to.Phone = from.Phone;
    }
}
