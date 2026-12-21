using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Api.Security;
using IMS.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace IMS.Api.Services;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
    Task<string?> CreateAccountAsync(string username, string password, string role, int? staffId, int? patientId);
    Task<bool> UsernameExistsAsync(string username);
}

// Logins: checks hashed passwords and issues signed JWT tokens that carry the user's role.
public class AuthService : IAuthService
{
    private readonly ImsDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<UserAccount> _hasher = new();

    public AuthService(ImsDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        var account = await _db.Accounts.Include(a => a.Staff).Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Username == request.Username);
        if (account is null) return null;

        var check = _hasher.VerifyHashedPassword(account, account.PasswordHash, request.Password);
        if (check == PasswordVerificationResult.Failed) return null;

        account.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var displayName = account.Staff?.FullName ?? account.Patient?.FullName ?? account.Username;
        var expires = DateTime.UtcNow.AddHours(8);

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, account.Username),
            new(ClaimTypes.Role, account.Role),
            new("display_name", displayName)
        };
        if (account.StaffId is not null) claims.Add(new(CurrentUser.StaffIdClaim, account.StaffId.Value.ToString()));
        if (account.PatientId is not null) claims.Add(new(CurrentUser.PatientIdClaim, account.PatientId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new LoginResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expires,
            Username = account.Username,
            Role = account.Role,
            DisplayName = displayName,
            StaffId = account.StaffId,
            PatientId = account.PatientId
        };
    }

    // Returns an error message, or null when the account was created.
    public async Task<string?> CreateAccountAsync(string username, string password, string role, int? staffId, int? patientId)
    {
        username = username.Trim();
        if (password.Length < 6) return "Password must be at least 6 characters.";
        if (await UsernameExistsAsync(username)) return $"Username '{username}' is already taken.";

        var account = new UserAccount { Username = username, Role = role, StaffId = staffId, PatientId = patientId };
        account.PasswordHash = _hasher.HashPassword(account, password);
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        return null;
    }

    public Task<bool> UsernameExistsAsync(string username) =>
        _db.Accounts.AnyAsync(a => a.Username == username.Trim());
}
