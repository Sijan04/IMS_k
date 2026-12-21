using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IDiseaseService
{
    Task<List<DiseaseDto>> GetAllAsync();
    Task<(DiseaseDto? Disease, string? Error)> CreateAsync(DiseaseDto dto);
    Task<(bool Found, string? Error)> DeleteAsync(int id);
}

// The fixed disease list used to classify images.
public class DiseaseService : IDiseaseService
{
    private readonly ImsDbContext _db;
    public DiseaseService(ImsDbContext db) => _db = db;

    public Task<List<DiseaseDto>> GetAllAsync() =>
        _db.Diseases.OrderBy(d => d.Name)
            .Select(d => new DiseaseDto { Id = d.Id, Name = d.Name, Description = d.Description, ImageCount = d.Images.Count })
            .ToListAsync();

    public async Task<(DiseaseDto? Disease, string? Error)> CreateAsync(DiseaseDto dto)
    {
        var name = dto.Name.Trim();
        if (await _db.Diseases.AnyAsync(d => d.Name == name)) return (null, $"'{name}' is already in the list.");
        var disease = new Disease { Name = name, Description = dto.Description };
        _db.Diseases.Add(disease);
        await _db.SaveChangesAsync();
        return (new DiseaseDto { Id = disease.Id, Name = disease.Name, Description = disease.Description }, null);
    }

    public async Task<(bool Found, string? Error)> DeleteAsync(int id)
    {
        var disease = await _db.Diseases.FindAsync(id);
        if (disease is null) return (false, null);
        if (await _db.Images.AnyAsync(i => i.DiseaseId == id))
            return (true, "This disease is used by images and cannot be deleted.");
        _db.Diseases.Remove(disease);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
