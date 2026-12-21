using IMS.Api.Data;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IReportService
{
    Task<SummaryReportDto> GetSummaryAsync();
    Task<PatientHistoryDto?> GetPatientHistoryAsync(int patientId);
}

// Totals (patients, cost, images by type/disease) and per-patient history reports.
public class ReportService : IReportService
{
    private readonly ImsDbContext _db;
    public ReportService(ImsDbContext db) => _db = db;

    public async Task<SummaryReportDto> GetSummaryAsync()
    {
        var byType = await _db.Images.GroupBy(i => i.ImageType)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var byDisease = await _db.Images.GroupBy(i => i.Disease!.Name)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

        var costPerPatient = await _db.Patients
            .Select(p => new PatientCostDto
            {
                PatientId = p.Id,
                PatientName = p.FullName,
                TaskCount = p.Tasks.Count,
                TotalCost = p.Tasks.Sum(t => (decimal?)t.Cost) ?? 0
            })
            .OrderByDescending(x => x.TotalCost)
            .ToListAsync();

        return new SummaryReportDto
        {
            TotalPatients = await _db.Patients.CountAsync(),
            TotalStaff = await _db.Staff.CountAsync(),
            TotalImages = await _db.Images.CountAsync(),
            TotalTasks = await _db.Tasks.CountAsync(),
            OpenTasks = await _db.Tasks.CountAsync(t => t.State != TaskState.Completed),
            DraftReports = await _db.DiagnosticReports.CountAsync(r => r.Status == ReportStatus.Draft),
            ConfirmedReports = await _db.DiagnosticReports.CountAsync(r => r.Status == ReportStatus.Confirmed),
            TotalCost = await _db.Tasks.SumAsync(t => (decimal?)t.Cost) ?? 0,
            ImagesByType = byType.ToDictionary(x => x.Key.ToString(), x => x.Count),
            ImagesByDisease = byDisease.ToDictionary(x => x.Key, x => x.Count),
            CostPerPatient = costPerPatient
        };
    }

    public async Task<PatientHistoryDto?> GetPatientHistoryAsync(int patientId)
    {
        var patient = await _db.Patients.AsNoTracking()
            .Include(p => p.Images).ThenInclude(i => i.Disease)
            .Include(p => p.Tasks).ThenInclude(t => t.Staff)
            .Include(p => p.Reports).ThenInclude(r => r.Author)
            .Include(p => p.Reports).ThenInclude(r => r.ConfirmedBy)
            .FirstOrDefaultAsync(p => p.Id == patientId);
        if (patient is null) return null;

        return new PatientHistoryDto
        {
            Patient = patient.ToDto(),
            Images = patient.Images.OrderBy(i => i.UploadedAt).Select(i =>
            {
                var d = i.ToDto();
                d.PatientName = patient.FullName;
                d.Status = Mapping.StatusFrom(patient.Reports.Where(r => r.ImageId == i.Id).Select(r => r.Status));
                return d;
            }).ToList(),
            Reports = patient.Reports.OrderBy(r => r.CreatedAt).Select(r => { var d = r.ToDto(); d.PatientName = patient.FullName; return d; }).ToList(),
            Tasks = patient.Tasks.OrderBy(t => t.CreatedAt).Select(t => { var d = t.ToDto(); d.PatientName = patient.FullName; return d; }).ToList(),
            TotalCost = patient.Tasks.Sum(t => t.Cost),
            GeneratedAt = DateTime.UtcNow
        };
    }
}
