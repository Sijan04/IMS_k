using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Api.Security;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IDiagnosticReportService
{
    Task<List<DiagnosticReportDto>> SearchAsync(int? patientId, ReportStatus? status);
    Task<DiagnosticReportDto?> GetByIdAsync(int id);
    Task<ServiceResult<DiagnosticReportDto>> CreateAsync(DiagnosticReportEditDto dto);
    Task<ServiceResult<DiagnosticReportDto>> UpdateAsync(int id, DiagnosticReportEditDto dto);
    Task<ServiceResult<DiagnosticReportDto>> ConfirmAsync(int id);
    Task<ServiceResult<bool>> DeleteAsync(int id);
}

// Workflow "image -> diagnosis":
//  1. a Radiologist or Doctor writes a Draft report (they become the author),
//  2. the author may edit the draft,
//  3. a Doctor who is NOT the author confirms it (four-eyes check); the report is then locked
//     and its conclusion becomes the patient's current diagnosis.
public class DiagnosticReportService : IDiagnosticReportService
{
    private readonly ImsDbContext _db;
    private readonly ICurrentUser _user;

    public DiagnosticReportService(ImsDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    private IQueryable<DiagnosticReport> WithDetails() => _db.DiagnosticReports.AsNoTracking()
        .Include(r => r.Patient).Include(r => r.Author).Include(r => r.ConfirmedBy)
        .Include(r => r.Image).ThenInclude(i => i!.Disease);

    public async Task<List<DiagnosticReportDto>> SearchAsync(int? patientId, ReportStatus? status)
    {
        var query = WithDetails();
        if (patientId is not null) query = query.Where(r => r.PatientId == patientId);
        if (status is not null) query = query.Where(r => r.Status == status);
        var list = await query.OrderByDescending(r => r.UpdatedAt).ToListAsync();
        return list.Select(r => r.ToDto()).ToList();
    }

    public async Task<DiagnosticReportDto?> GetByIdAsync(int id) =>
        (await WithDetails().FirstOrDefaultAsync(r => r.Id == id))?.ToDto();

    public async Task<ServiceResult<DiagnosticReportDto>> CreateAsync(DiagnosticReportEditDto dto)
    {
        if (_user.StaffId is null) return ServiceResult<DiagnosticReportDto>.Forbidden("Only staff accounts can write reports.");
        var error = await ValidateAsync(dto);
        if (error is not null) return ServiceResult<DiagnosticReportDto>.Invalid(error);

        var report = new DiagnosticReport
        {
            PatientId = dto.PatientId,
            ImageId = dto.ImageId,
            Findings = dto.Findings,
            Conclusion = dto.Conclusion,
            AuthorStaffId = _user.StaffId.Value,
            Status = ReportStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.DiagnosticReports.Add(report);
        await _db.SaveChangesAsync();
        return ServiceResult<DiagnosticReportDto>.Ok((await GetByIdAsync(report.Id))!);
    }

    public async Task<ServiceResult<DiagnosticReportDto>> UpdateAsync(int id, DiagnosticReportEditDto dto)
    {
        var report = await _db.DiagnosticReports.FindAsync(id);
        if (report is null) return ServiceResult<DiagnosticReportDto>.NotFound();
        if (report.Status == ReportStatus.Confirmed)
            return ServiceResult<DiagnosticReportDto>.Invalid("A confirmed report is locked and cannot be changed.");
        if (report.AuthorStaffId != _user.StaffId)
            return ServiceResult<DiagnosticReportDto>.Forbidden("Only the author can edit a draft report.");
        var error = await ValidateAsync(dto);
        if (error is not null) return ServiceResult<DiagnosticReportDto>.Invalid(error);

        report.PatientId = dto.PatientId;
        report.ImageId = dto.ImageId;
        report.Findings = dto.Findings;
        report.Conclusion = dto.Conclusion;
        report.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult<DiagnosticReportDto>.Ok((await GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<DiagnosticReportDto>> ConfirmAsync(int id)
    {
        var report = await _db.DiagnosticReports.Include(r => r.Patient).FirstOrDefaultAsync(r => r.Id == id);
        if (report is null) return ServiceResult<DiagnosticReportDto>.NotFound();
        if (report.Status == ReportStatus.Confirmed)
            return ServiceResult<DiagnosticReportDto>.Invalid("This report is already confirmed.");
        if (_user.StaffId is null)
            return ServiceResult<DiagnosticReportDto>.Forbidden("Only staff accounts can confirm reports.");
        if (report.AuthorStaffId == _user.StaffId)
            return ServiceResult<DiagnosticReportDto>.Invalid("A report must be confirmed by a different doctor than its author.");

        report.Status = ReportStatus.Confirmed;
        report.ConfirmedByStaffId = _user.StaffId;
        report.ConfirmedAt = DateTime.UtcNow;
        report.UpdatedAt = report.ConfirmedAt.Value;
        report.Patient!.Diagnosis = report.Conclusion;   // confirmed diagnosis goes on the patient record
        await _db.SaveChangesAsync();
        return ServiceResult<DiagnosticReportDto>.Ok((await GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id)
    {
        var report = await _db.DiagnosticReports.FindAsync(id);
        if (report is null) return ServiceResult<bool>.NotFound();
        if (report.Status == ReportStatus.Confirmed)
            return ServiceResult<bool>.Invalid("Confirmed reports are part of the medical record and cannot be deleted.");
        if (report.AuthorStaffId != _user.StaffId && _user.Role != AppRoles.Administrator)
            return ServiceResult<bool>.Forbidden("Only the author or an administrator can delete a draft.");
        _db.DiagnosticReports.Remove(report);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    private async Task<string?> ValidateAsync(DiagnosticReportEditDto dto)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == dto.PatientId))
            return $"Patient {dto.PatientId} does not exist.";
        if (dto.ImageId is not null && !await _db.Images.AnyAsync(i => i.Id == dto.ImageId && i.PatientId == dto.PatientId))
            return $"Image {dto.ImageId} does not belong to patient {dto.PatientId}.";
        return null;
    }
}
