// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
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
    Task<(Stream Content, string ContentType)?> OpenPreviewAsync(int id);
    Task<List<DicomTagDto>?> GetDicomTagsAsync(int id);
    Task<(ImageDto? Image, string? Error)> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size);
    Task<bool> DeleteAsync(int id);
}

// Medical images: upload, classify by type and disease (from the fixed list), search and download.
public class ImageService : IImageService
{
    private readonly ImsDbContext _db;
    private readonly IImageStorage _storage;
    private readonly IDicomProcessor _dicom;

    public ImageService(ImsDbContext db, IImageStorage storage, IDicomProcessor dicom)
    {
        _db = db;
        _storage = storage;
        _dicom = dicom;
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

    // Picture preview for the browser: the file itself for PNG/JPEG, the rendered PNG for DICOM.
    public async Task<(Stream Content, string ContentType)?> OpenPreviewAsync(int id)
    {
        var image = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (image is null) return null;
        if (image.IsDicom)
        {
            var png = image.PreviewFileName is null ? null : _storage.Open(image.PreviewFileName);
            return png is null ? null : (png, "image/png");
        }
        if (!Mapping.IsBrowserImage(image.ContentType)) return null;
        var stream = _storage.Open(image.StoredFileName);
        return stream is null ? null : (stream, image.ContentType);
    }

    // Non-identifying DICOM tags of a stored file (null when the image is not DICOM).
    public async Task<List<DicomTagDto>?> GetDicomTagsAsync(int id)
    {
        var image = await _db.Images.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (image is null || !image.IsDicom) return null;
        await using var stream = _storage.Open(image.StoredFileName);
        return stream is null ? null : await _dicom.ReadTagsAsync(stream);
    }

    public async Task<(ImageDto? Image, string? Error)> UploadAsync(ImageUploadDto meta, Stream content, string fileName, string contentType, long size)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == meta.PatientId)) return (null, $"Patient {meta.PatientId} does not exist.");
        if (!await _db.Diseases.AnyAsync(d => d.Id == meta.DiseaseId)) return (null, $"Disease {meta.DiseaseId} is not in the list.");

        // Read the whole upload once, so we can check whether it is DICOM.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        var bytes = buffer.ToArray();

        var image = new MedicalImage
        {
            PatientId = meta.PatientId,
            ImageType = meta.ImageType,
            DiseaseId = meta.DiseaseId,
            Description = meta.Description,
            FileName = Path.GetFileName(fileName),
            ContentType = contentType,
            SizeBytes = size,
            UploadedAt = DateTime.UtcNow
        };

        if (_dicom.LooksLikeDicom(fileName, bytes))
        {
            var dicom = await _dicom.ProcessAsync(new MemoryStream(bytes), meta.PatientId);
            if (dicom.Error is not null) return (null, dicom.Error);

            image.IsDicom = true;
            image.ContentType = "application/dicom";
            image.ImageType = dicom.ImageType ?? meta.ImageType;   // the file's own Modality wins
            image.DicomModality = dicom.Modality;
            image.BodyPart = dicom.BodyPart;
            image.StudyDescription = dicom.StudyDescription;
            image.StudyDate = dicom.StudyDate;
            image.PixelWidth = dicom.Width;
            image.PixelHeight = dicom.Height;
            image.SizeBytes = dicom.DeidentifiedFile.Length;
            image.StoredFileName = await _storage.SaveBytesAsync(dicom.DeidentifiedFile, ".dcm");
            if (dicom.PreviewPng is not null)
                image.PreviewFileName = await _storage.SaveBytesAsync(dicom.PreviewPng, ".png");
        }
        else
        {
            image.StoredFileName = await _storage.SaveBytesAsync(bytes, Path.GetExtension(fileName));
        }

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
        if (image.PreviewFileName is not null) _storage.Delete(image.PreviewFileName);
        return true;
    }
}
