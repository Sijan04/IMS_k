using IMS.Api.Models;
using IMS.Api.Services;
using IMS.Shared;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Data;

// Development only: makes sure the demo logins exist so the system can be shown straight away.
//   admin / Admin@123          Administrator
//   doctor / Doctor@123        Doctor        (Dr. Imran Ahmed)
//   doctor2 / Doctor@123       Doctor        (Dr. Sara Khan)   - second doctor to confirm reports
//   radiologist / Radio@123    Radiologist   (Dr. Ayesha Rahman)
//   patient / Patient@123      Patient       (first patient in the list)
public static class DemoDataSeeder
{
    public static async Task SeedAsync(ImsDbContext db, IAuthService auth)
    {
        await EnsureLoginAsync(db, auth, "admin", "Admin@123", StaffRole.Administrator, "System Administrator");
        await EnsureLoginAsync(db, auth, "doctor", "Doctor@123", StaffRole.Doctor, "Dr. Imran Ahmed");
        await EnsureLoginAsync(db, auth, "doctor2", "Doctor@123", StaffRole.Doctor, "Dr. Sara Khan");
        await EnsureLoginAsync(db, auth, "radiologist", "Radio@123", StaffRole.Radiologist, "Dr. Ayesha Rahman");

        if (!await auth.UsernameExistsAsync("patient"))
        {
            var patient = await db.Patients.OrderBy(p => p.Id).FirstOrDefaultAsync();
            if (patient is null)
            {
                patient = new Patient { FullName = "Karim Hossain", Address = "12 Lake Road, Dhaka", DateOfBirth = new DateTime(1980, 5, 1) };
                db.Patients.Add(patient);
                await db.SaveChangesAsync();
            }
            if (!await db.Accounts.AnyAsync(a => a.PatientId == patient.Id))
                await auth.CreateAccountAsync("patient", "Patient@123", AppRoles.Patient, null, patient.Id);
        }
    }

    // Uses an existing staff member with this name (or creates one) and gives them a login.
    private static async Task EnsureLoginAsync(ImsDbContext db, IAuthService auth, string username, string password, StaffRole role, string fullName)
    {
        if (await auth.UsernameExistsAsync(username)) return;
        var staff = await db.Staff.FirstOrDefaultAsync(s => s.FullName == fullName && s.Role == role);
        if (staff is null)
        {
            staff = new Staff { FullName = fullName, Role = role, Department = role == StaffRole.Administrator ? "IT" : "Radiology" };
            db.Staff.Add(staff);
            await db.SaveChangesAsync();
        }
        if (!await db.Accounts.AnyAsync(a => a.StaffId == staff.Id))
            await auth.CreateAccountAsync(username, password, role.ToString(), staff.Id, null);
    }
}
