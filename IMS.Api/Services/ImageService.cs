using IMS.Api.Data;
using IMS.Api.Models;
using IMS.Shared;
using IMS.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Services;

public interface IImageService
{
    Task<List<ImageDto>> SearchAsync(int? patientId, ImageType? type, string? disease);
    Task<ImageDto?> GetByIdAsync(int id);
    Task<(Stream Content, string ContentType, string FileName)?> OpenFileAsync(int id);
    Task<ImageDto?> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size);
    Task<bool> DeleteAsync(int id);
}

// Medical images: upload, classify by type/disease, search and download.
public class ImageService : IImageService
{
    private readonly ImsDbContext _db;
    private readonly IImageStorage _storage;

    public ImageService(ImsDbContext db, IImageStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<List<ImageDto>> SearchAsync(int? patientId, ImageType? type, string? disease)
    {
        var query = _db.Images.AsNoTracking().Include(i => i.Patient).AsQueryable();
        if (patientId is not null) query = query.Where(i => i.PatientId == patientId);
        if (type is not null) query = query.Where(i => i.ImageType == type);
        if (!string.IsNullOrWhiteSpace(disease)) query = query.Where(i => i.Disease.Contains(disease));
        var list = await query.OrderByDescending(i => i.UploadedAt).ToListAsync();
        return list.Select(i => i.ToDto()).ToList();
    }

    public async Task<ImageDto?> GetByIdAsync(int id) =>
        (await _db.Images.AsNoTracking().Include(i => i.Patient).FirstOrDefaultAsync(i => i.Id == id))?.ToDto();

    public async Task<(Stream Content, string ContentType, string FileName)?> OpenFileAsync(int id)
    {
        var image = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (image is null) return null;
        var stream = _storage.Open(image.StoredFileName);
        return stream is null ? null : (stream, image.ContentType, image.FileName);
    }

    // Returns null when the patient does not exist.
    public async Task<ImageDto?> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size)
    {
        var patient = await _db.Patients.FindAsync(meta.PatientId);
        if (patient is null) return null;

        var stored = await _storage.SaveAsync(content, fileName);
        var image = new MedicalImage
        {
            PatientId = meta.PatientId,
            ImageType = meta.ImageType,
            Disease = meta.Disease.Trim(),
            Description = meta.Description,
            FileName = Path.GetFileName(fileName),
            StoredFileName = stored,
            ContentType = contentType,
            SizeBytes = size,
            UploadedAt = DateTime.UtcNow
        };
        _db.Images.Add(image);
        await _db.SaveChangesAsync();
        image.Patient = patient;
        return image.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var image = await _db.Images.FindAsync(id);
        if (image is null) return false;

        // Keep any tasks that referred to this image, just unlink them.
        await _db.Tasks.Where(t => t.ImageId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ImageId, (int?)null));

        _db.Images.Remove(image);
        await _db.SaveChangesAsync();
        _storage.Delete(image.StoredFileName);
        return true;
    }
}
