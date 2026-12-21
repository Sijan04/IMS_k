using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IImageService
{
    Task<List<ImageDto>> SearchAsync(int? patientId, ImageType? type, int? diseaseId, string? disease);
    Task<ImageDto?> GetByIdAsync(int id);
    Task<(Stream Content, string ContentType, string FileName)?> OpenFileAsync(int id);
    Task<(ImageDto? Image, string? Error)> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size);
    Task<bool> DeleteAsync(int id);
}

// Medical images: upload, classify by type and disease (from the fixed list), search and download.
public class ImageService : IImageService
{
    private readonly ImsDbContext _db;
    private readonly IImageStorage _storage;

    public ImageService(ImsDbContext db, IImageStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<List<ImageDto>> SearchAsync(int? patientId, ImageType? type, int? diseaseId, string? disease)
    {
        var query = _db.Images.AsNoTracking().Include(i => i.Patient).Include(i => i.Disease).AsQueryable();
        if (patientId is not null) query = query.Where(i => i.PatientId == patientId);
        if (type is not null) query = query.Where(i => i.ImageType == type);
        if (diseaseId is not null) query = query.Where(i => i.DiseaseId == diseaseId);
        if (!string.IsNullOrWhiteSpace(disease)) query = query.Where(i => i.Disease!.Name.Contains(disease));
        var list = await query.OrderByDescending(i => i.UploadedAt).ToListAsync();
        return await WithStatusAsync(list);
    }

    public async Task<ImageDto?> GetByIdAsync(int id)
    {
        var image = await _db.Images.AsNoTracking().Include(i => i.Patient).Include(i => i.Disease)
            .FirstOrDefaultAsync(i => i.Id == id);
        return image is null ? null : (await WithStatusAsync(new List<MedicalImage> { image }))[0];
    }

    // Adds the workflow status (Uploaded / Reported / Diagnosed) worked out from diagnostic reports.
    private async Task<List<ImageDto>> WithStatusAsync(List<MedicalImage> images)
    {
        var ids = images.Select(i => i.Id).ToList();
        var reports = await _db.DiagnosticReports.Where(r => r.ImageId != null && ids.Contains(r.ImageId.Value))
            .Select(r => new { r.ImageId, r.Status }).ToListAsync();
        return images.Select(i =>
        {
            var dto = i.ToDto();
            dto.Status = Mapping.StatusFrom(reports.Where(r => r.ImageId == i.Id).Select(r => r.Status));
            return dto;
        }).ToList();
    }

    public async Task<(Stream Content, string ContentType, string FileName)?> OpenFileAsync(int id)
    {
        var image = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (image is null) return null;
        var stream = _storage.Open(image.StoredFileName);
        return stream is null ? null : (stream, image.ContentType, image.FileName);
    }

    public async Task<(ImageDto? Image, string? Error)> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == meta.PatientId)) return (null, $"Patient {meta.PatientId} does not exist.");
        if (!await _db.Diseases.AnyAsync(d => d.Id == meta.DiseaseId)) return (null, $"Disease {meta.DiseaseId} is not in the list.");

        var stored = await _storage.SaveAsync(content, fileName);
        var image = new MedicalImage
        {
            PatientId = meta.PatientId,
            ImageType = meta.ImageType,
            DiseaseId = meta.DiseaseId,
            Description = meta.Description,
            FileName = Path.GetFileName(fileName),
            StoredFileName = stored,
            ContentType = contentType,
            SizeBytes = size,
            UploadedAt = DateTime.UtcNow
        };
        _db.Images.Add(image);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(image.Id), null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var image = await _db.Images.FindAsync(id);
        if (image is null) return false;

        // Keep tasks and reports that referred to this image, just unlink them.
        await _db.Tasks.Where(t => t.ImageId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ImageId, (int?)null));
        await _db.DiagnosticReports.Where(r => r.ImageId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ImageId, (int?)null));

        _db.Images.Remove(image);
        await _db.SaveChangesAsync();
        _storage.Delete(image.StoredFileName);
        return true;
    }
}
