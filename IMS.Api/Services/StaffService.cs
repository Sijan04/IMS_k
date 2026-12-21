using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IStaffService
{
    Task<List<StaffDto>> GetAllAsync(string? search = null);
    Task<StaffDto?> GetByIdAsync(int id);
    Task<(StaffDto? Staff, string? Error)> CreateAsync(StaffDto staff);
    Task<bool> UpdateAsync(int id, StaffDto staff);
    Task<(bool Found, string? Error)> DeleteAsync(int id);
}

// Medical staff accounts.
public class StaffService : IStaffService
{
    private readonly ImsDbContext _db;
    private readonly IAuthService _auth;

    public StaffService(ImsDbContext db, IAuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    public async Task<List<StaffDto>> GetAllAsync(string? search = null)
    {
        var query = _db.Staff.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.FullName.Contains(search) || s.Id.ToString() == search);
        var list = await query.OrderBy(s => s.FullName).ToListAsync();
        var logins = await LoginsAsync(list.Select(s => s.Id));
        return list.Select(s => WithLogin(s.ToDto(), logins)).ToList();
    }

    public async Task<StaffDto?> GetByIdAsync(int id)
    {
        var staff = await _db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        return staff is null ? null : WithLogin(staff.ToDto(), await LoginsAsync(new[] { id }));
    }

    // Creates the staff member and, if a username was given, their login (role = staff role).
    public async Task<(StaffDto? Staff, string? Error)> CreateAsync(StaffDto dto)
    {
        var wantsLogin = !string.IsNullOrWhiteSpace(dto.Username);
        if (wantsLogin && string.IsNullOrEmpty(dto.Password)) return (null, "Enter a password for the login.");
        if (wantsLogin && await _auth.UsernameExistsAsync(dto.Username!)) return (null, $"Username '{dto.Username}' is already taken.");

        var staff = new Staff { CreatedAt = DateTime.UtcNow };
        Copy(dto, staff);
        _db.Staff.Add(staff);
        await _db.SaveChangesAsync();

        if (wantsLogin)
        {
            var error = await _auth.CreateAccountAsync(dto.Username!, dto.Password!, staff.Role.ToString(), staff.Id, null);
            if (error is not null) return (null, error);
        }
        return (await GetByIdAsync(staff.Id), null);
    }

    private async Task<Dictionary<int, string>> LoginsAsync(IEnumerable<int> staffIds)
    {
        var ids = staffIds.ToList();
        return await _db.Accounts.Where(a => a.StaffId != null && ids.Contains(a.StaffId.Value))
            .ToDictionaryAsync(a => a.StaffId!.Value, a => a.Username);
    }

    private static StaffDto WithLogin(StaffDto dto, Dictionary<int, string> logins)
    {
        dto.Username = logins.GetValueOrDefault(dto.Id);
        return dto;
    }

    public async Task<bool> UpdateAsync(int id, StaffDto dto)
    {
        var existing = await _db.Staff.FindAsync(id);
        if (existing is null) return false;
        Copy(dto, existing);
        // Keep the login's role in step with the staff role.
        await _db.Accounts.Where(a => a.StaffId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Role, existing.Role.ToString()));
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Found, string? Error)> DeleteAsync(int id)
    {
        var existing = await _db.Staff.FindAsync(id);
        if (existing is null) return (false, null);
        if (await _db.DiagnosticReports.AnyAsync(r => r.AuthorStaffId == id || r.ConfirmedByStaffId == id))
            return (true, "This staff member has signed diagnostic reports, which are part of the medical record, so the account cannot be deleted.");
        _db.Staff.Remove(existing);   // their tasks stay, unassigned (SetNull); their login is removed (cascade)
        await _db.SaveChangesAsync();
        return (true, null);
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
