// AI-generated: written with Claude (Anthropic). Not part of the CI7250 coursework submission.
using FellowOakDicom;
using FellowOakDicom.Imaging;
using IMS.Shared;
using IMS.Shared.Dtos;

namespace IMS.Api.Services;

// What we learned from an uploaded DICOM file.
public class DicomResult
{
    public string? Error { get; set; }                  // set when the file is not valid DICOM
    public string? Modality { get; set; }
    public ImageType? ImageType { get; set; }           // null when the modality is not MRI/CT/X-ray/US
    public string? BodyPart { get; set; }
    public string? StudyDescription { get; set; }
    public DateTime? StudyDate { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public byte[] DeidentifiedFile { get; set; } = Array.Empty<byte>();
    public byte[]? PreviewPng { get; set; }             // null when the pixels could not be rendered
    public int RemovedIdentifiers { get; set; }
}

public interface IDicomProcessor
{
    bool LooksLikeDicom(string fileName, byte[] start);
    Task<DicomResult> ProcessAsync(Stream content, int imsPatientId);
    Task<List<DicomTagDto>> ReadTagsAsync(Stream storedFile);
}

// DICOM handling with fo-dicom:
//  1. opens the file (rejects anything that is not valid DICOM),
//  2. reads Modality (0008,0060) to classify the image as MRI / CT / X-ray / Ultrasound,
//  3. removes patient-identifying tags before the file is stored (privacy) and puts the IMS
//     patient ID in their place, so the file can still be matched to its patient,
//  4. renders the pixels to a PNG preview the browser can show.
public class DicomProcessor : IDicomProcessor
{
    // Tags that identify a person. They are removed from every stored DICOM file.
    private static readonly DicomTag[] IdentifyingTags =
    {
        DicomTag.PatientName, DicomTag.PatientBirthDate, DicomTag.PatientBirthTime,
        DicomTag.PatientAddress, DicomTag.PatientTelephoneNumbers, DicomTag.OtherPatientIDsSequence,
        DicomTag.OtherPatientNames, DicomTag.PatientMotherBirthName, DicomTag.MilitaryRank,
        DicomTag.EthnicGroups, DicomTag.PatientComments,
        DicomTag.ReferringPhysicianName, DicomTag.PerformingPhysicianName, DicomTag.OperatorsName,
        DicomTag.PhysiciansOfRecord, DicomTag.InstitutionName, DicomTag.InstitutionAddress,
        DicomTag.AccessionNumber, DicomTag.StationName, DicomTag.DeviceSerialNumber
    };

    // Non-identifying tags shown on the image page.
    private static readonly DicomTag[] DisplayTags =
    {
        DicomTag.Modality, DicomTag.BodyPartExamined, DicomTag.StudyDescription, DicomTag.SeriesDescription,
        DicomTag.StudyDate, DicomTag.Manufacturer, DicomTag.ManufacturerModelName,
        DicomTag.Rows, DicomTag.Columns, DicomTag.BitsStored, DicomTag.PhotometricInterpretation,
        DicomTag.SliceThickness, DicomTag.PixelSpacing, DicomTag.PatientSex, DicomTag.PatientAge,
        DicomTag.PatientID, DicomTag.PatientIdentityRemoved, DicomTag.DeidentificationMethod
    };

    public bool LooksLikeDicom(string fileName, byte[] start) =>
        Path.GetExtension(fileName).Equals(".dcm", StringComparison.OrdinalIgnoreCase) ||
        (start.Length >= 132 && start[128] == 'D' && start[129] == 'I' && start[130] == 'C' && start[131] == 'M');

    public async Task<DicomResult> ProcessAsync(Stream content, int imsPatientId)
    {
        DicomFile file;
        try
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer);
            buffer.Position = 0;
            file = await DicomFile.OpenAsync(buffer, FileReadOption.ReadAll);
        }
        catch (Exception)   // any read failure means the upload is not usable DICOM
        {
            return new DicomResult { Error = "This file is not a valid DICOM file." };
        }

        var ds = file.Dataset;
        if (!ds.Contains(DicomTag.PixelData))
            return new DicomResult { Error = "This DICOM file contains no image (no pixel data)." };

        var modality = ds.GetSingleValueOrDefault<string?>(DicomTag.Modality, null)?.Trim().ToUpperInvariant();
        var result = new DicomResult
        {
            Modality = modality,
            ImageType = MapModality(modality),
            BodyPart = ds.GetSingleValueOrDefault<string?>(DicomTag.BodyPartExamined, null),
            StudyDescription = Truncate(ds.GetSingleValueOrDefault<string?>(DicomTag.StudyDescription, null), 128),
            StudyDate = ds.TryGetSingleValue(DicomTag.StudyDate, out DateTime date) ? date : null,
            Width = ds.GetSingleValueOrDefault<int?>(DicomTag.Columns, null),
            Height = ds.GetSingleValueOrDefault<int?>(DicomTag.Rows, null)
        };

        // ---- Privacy: strip identifying tags, keep only the IMS patient ID.
        foreach (var tag in IdentifyingTags)
        {
            if (ds.Contains(tag))
            {
                ds.Remove(tag);
                result.RemovedIdentifiers++;
            }
        }
        ds.AddOrUpdate(DicomTag.PatientID, $"IMS-{imsPatientId}");
        ds.AddOrUpdate(DicomTag.PatientIdentityRemoved, "YES");
        ds.AddOrUpdate(DicomTag.DeidentificationMethod, "IMS: identifying tags removed on upload");

        using (var output = new MemoryStream())
        {
            await file.SaveAsync(output);
            result.DeidentifiedFile = output.ToArray();
        }

        // ---- Preview: render the first frame to PNG. Compressed files (e.g. JPEG 2000) need extra
        //      codecs that are not installed, so for those the preview is simply skipped.
        try
        {
            var image = new DicomImage(ds).RenderImage();
            result.PreviewPng = PngWriter.FromBgra(image.AsBytes(), image.Width, image.Height);
        }
        catch (Exception)
        {
            result.PreviewPng = null;
        }

        return result;
    }

    public async Task<List<DicomTagDto>> ReadTagsAsync(Stream storedFile)
    {
        var file = await DicomFile.OpenAsync(storedFile, FileReadOption.SkipLargeTags);
        var list = new List<DicomTagDto>();
        foreach (var tag in DisplayTags)
        {
            if (!file.Dataset.Contains(tag)) continue;
            var value = string.Join("\\", file.Dataset.GetValues<string>(tag));
            list.Add(new DicomTagDto
            {
                Tag = $"({tag.Group:X4},{tag.Element:X4})",
                Name = tag.DictionaryEntry.Name,
                Value = value
            });
        }
        return list;
    }

    // DICOM modality codes -> our image types.
    public static ImageType? MapModality(string? modality) => modality switch
    {
        "MR" => IMS.Shared.ImageType.MRI,
        "CT" => IMS.Shared.ImageType.CT,
        "CR" or "DX" or "DR" or "RG" or "XA" or "RF" or "MG" or "IO" or "PX" => IMS.Shared.ImageType.XRay,
        "US" => IMS.Shared.ImageType.Ultrasound,
        _ => null
    };

    private static string? Truncate(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
