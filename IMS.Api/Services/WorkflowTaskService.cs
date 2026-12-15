using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IWorkflowTaskService
{
    Task<List<WorkflowTaskDto>> SearchAsync(int? patientId, int? staffId, TaskState? state);
    Task<WorkflowTaskDto?> GetByIdAsync(int id);
    Task<(WorkflowTaskDto? Task, string? Error)> CreateAsync(WorkflowTaskDto dto);
    Task<(bool Found, string? Error)> UpdateAsync(int id, WorkflowTaskDto dto);
    Task<bool> DeleteAsync(int id);
}

// Workflow tasks: each is time-stamped when created/completed and carries a cost.
public class WorkflowTaskService : IWorkflowTaskService
{
    private readonly ImsDbContext _db;
    public WorkflowTaskService(ImsDbContext db) => _db = db;

    private IQueryable<WorkflowTask> WithNames() =>
        _db.Tasks.AsNoTracking().Include(t => t.Patient).Include(t => t.Staff);

    public async Task<List<WorkflowTaskDto>> SearchAsync(int? patientId, int? staffId, TaskState? state)
    {
        var query = WithNames();
        if (patientId is not null) query = query.Where(t => t.PatientId == patientId);
        if (staffId is not null) query = query.Where(t => t.StaffId == staffId);
        if (state is not null) query = query.Where(t => t.State == state);
        var list = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
        return list.Select(t => t.ToDto()).ToList();
    }

    public async Task<WorkflowTaskDto?> GetByIdAsync(int id) =>
        (await WithNames().FirstOrDefaultAsync(t => t.Id == id))?.ToDto();

    public async Task<(WorkflowTaskDto? Task, string? Error)> CreateAsync(WorkflowTaskDto dto)
    {
        var error = await ValidateLinksAsync(dto);
        if (error is not null) return (null, error);

        var task = new WorkflowTask { CreatedAt = DateTime.UtcNow };
        Copy(dto, task);
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(task.Id), null);
    }

    public async Task<(bool Found, string? Error)> UpdateAsync(int id, WorkflowTaskDto dto)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task is null) return (false, null);
        var error = await ValidateLinksAsync(dto);
        if (error is not null) return (true, error);
        Copy(dto, task);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task is null) return false;
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<string?> ValidateLinksAsync(WorkflowTaskDto dto)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == dto.PatientId))
            return $"Patient {dto.PatientId} does not exist.";
        if (dto.StaffId is not null && !await _db.Staff.AnyAsync(s => s.Id == dto.StaffId))
            return $"Staff {dto.StaffId} does not exist.";
        if (dto.ImageId is not null && !await _db.Images.AnyAsync(i => i.Id == dto.ImageId && i.PatientId == dto.PatientId))
            return $"Image {dto.ImageId} does not exist for patient {dto.PatientId}.";
        return null;
    }

    private static void Copy(WorkflowTaskDto from, WorkflowTask to)
    {
        to.PatientId = from.PatientId;
        to.StaffId = from.StaffId;
        to.ImageId = from.ImageId;
        to.Title = from.Title;
        to.Notes = from.Notes;
        to.Cost = from.Cost;

        // Time-stamp completion automatically.
        if (from.State == TaskState.Completed && to.State != TaskState.Completed)
            to.CompletedAt = DateTime.UtcNow;
        else if (from.State != TaskState.Completed)
            to.CompletedAt = null;
        to.State = from.State;
    }
}
