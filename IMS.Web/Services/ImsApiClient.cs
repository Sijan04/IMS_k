// AI-generated: written/changed with Claude (Anthropic), incl. the DICOM support. Not part of the CI7250 coursework submission.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IMS.Shared;
using IMS.Shared.Dtos;

namespace IMS.Web.Services;

// Thrown when the API rejects a request (e.g. validation error); the message is shown to the user.
public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public ApiException(HttpStatusCode status, string message) : base(message) => StatusCode = status;
}

// Typed HTTP client: the only way IMS.Web reaches data. Base address and API key come from "ImsApi" config.
public class ImsApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    public ImsApiClient(HttpClient http) => _http = http;

    // ---------- Login ----------
    // Returns null when the username or password is wrong.
    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        using var response = await _http.PostAsJsonAsync("api/auth/login", request, Json);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<LoginResponseDto>(Json);
    }

    // ---------- Patients ----------
    public Task<List<PatientDto>> GetPatientsAsync(string? search = null) =>
        GetListAsync<PatientDto>("api/patients" + Query(("search", search)));
    public Task<PatientDto?> GetPatientAsync(int id) => GetOrNullAsync<PatientDto>($"api/patients/{id}");
    public Task<PatientDto> CreatePatientAsync(PatientDto dto) => PostAsync<PatientDto>("api/patients", dto);
    public Task<bool> UpdatePatientAsync(int id, PatientDto dto) => PutAsync($"api/patients/{id}", dto);
    public Task<bool> DeletePatientAsync(int id) => DeleteAsync($"api/patients/{id}");

    // ---------- Staff ----------
    public Task<List<StaffDto>> GetStaffAsync(string? search = null) =>
        GetListAsync<StaffDto>("api/staff" + Query(("search", search)));
    public Task<StaffDto?> GetStaffMemberAsync(int id) => GetOrNullAsync<StaffDto>($"api/staff/{id}");
    public Task<StaffDto> CreateStaffAsync(StaffDto dto) => PostAsync<StaffDto>("api/staff", dto);
    public Task<bool> UpdateStaffAsync(int id, StaffDto dto) => PutAsync($"api/staff/{id}", dto);
    public Task<bool> DeleteStaffAsync(int id) => DeleteAsync($"api/staff/{id}");

    // ---------- Images ----------
    public Task<List<ImageDto>> GetImagesAsync(int? patientId = null, ImageType? type = null, int? diseaseId = null) =>
        GetListAsync<ImageDto>("api/images" + Query(("patientId", patientId?.ToString()), ("type", type?.ToString()), ("diseaseId", diseaseId?.ToString())));
    public Task<ImageDto?> GetImageAsync(int id) => GetOrNullAsync<ImageDto>($"api/images/{id}");
    public Task<bool> DeleteImageAsync(int id) => DeleteAsync($"api/images/{id}");

    public async Task<ImageDto> UploadImageAsync(ImageUploadDto meta, Stream file, string fileName, string contentType)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(meta.PatientId.ToString()), nameof(meta.PatientId));
        form.Add(new StringContent(meta.ImageType.ToString()), nameof(meta.ImageType));
        form.Add(new StringContent(meta.DiseaseId.ToString()), nameof(meta.DiseaseId));
        if (!string.IsNullOrEmpty(meta.Description))
            form.Add(new StringContent(meta.Description), nameof(meta.Description));
        var fileContent = new StreamContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType);
        form.Add(fileContent, "file", fileName);

        using var response = await _http.PostAsync("api/images", form);
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<ImageDto>(Json))!;
    }

    // Returns the raw image bytes (the browser never talks to the API directly, so the key stays secret).
    // Patients use their own endpoint, which only returns their own images.
    public async Task<(byte[] Bytes, string ContentType)?> GetImageFileAsync(int id, bool asPatient = false)
    {
        using var response = await _http.GetAsync(asPatient ? $"api/me/images/{id}/file" : $"api/images/{id}/file");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadAsByteArrayAsync(),
                response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream");
    }

    // Browser-friendly picture of an image (PNG rendered from DICOM when needed); null when none exists.
    public async Task<(byte[] Bytes, string ContentType)?> GetImagePreviewAsync(int id, bool asPatient = false)
    {
        using var response = await _http.GetAsync(asPatient ? $"api/me/images/{id}/preview" : $"api/images/{id}/preview");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadAsByteArrayAsync(),
                response.Content.Headers.ContentType?.MediaType ?? "image/png");
    }

    // Non-identifying DICOM tags of a stored DICOM file.
    public async Task<List<DicomTagDto>> GetDicomTagsAsync(int id) =>
        await GetOrNullAsync<List<DicomTagDto>>($"api/images/{id}/dicom-tags") ?? new();

    // ---------- Workflow tasks ----------
    public Task<List<WorkflowTaskDto>> GetTasksAsync(int? patientId = null, int? staffId = null, TaskState? state = null) =>
        GetListAsync<WorkflowTaskDto>("api/tasks" + Query(("patientId", patientId?.ToString()), ("staffId", staffId?.ToString()), ("state", state?.ToString())));
    public Task<WorkflowTaskDto?> GetTaskAsync(int id) => GetOrNullAsync<WorkflowTaskDto>($"api/tasks/{id}");
    public Task<WorkflowTaskDto> CreateTaskAsync(WorkflowTaskDto dto) => PostAsync<WorkflowTaskDto>("api/tasks", dto);
    public Task<bool> UpdateTaskAsync(int id, WorkflowTaskDto dto) => PutAsync($"api/tasks/{id}", dto);
    public Task<bool> DeleteTaskAsync(int id) => DeleteAsync($"api/tasks/{id}");

    // ---------- Diseases ----------
    public Task<List<DiseaseDto>> GetDiseasesAsync() => GetListAsync<DiseaseDto>("api/diseases");
    public Task<DiseaseDto> CreateDiseaseAsync(DiseaseDto dto) => PostAsync<DiseaseDto>("api/diseases", dto);
    public Task<bool> DeleteDiseaseAsync(int id) => DeleteAsync($"api/diseases/{id}");

    // ---------- Diagnostic reports ----------
    public Task<List<DiagnosticReportDto>> GetDiagnosticsAsync(int? patientId = null, ReportStatus? status = null) =>
        GetListAsync<DiagnosticReportDto>("api/diagnostics" + Query(("patientId", patientId?.ToString()), ("status", status?.ToString())));
    public Task<DiagnosticReportDto?> GetDiagnosticAsync(int id) => GetOrNullAsync<DiagnosticReportDto>($"api/diagnostics/{id}");
    public Task<DiagnosticReportDto> CreateDiagnosticAsync(DiagnosticReportEditDto dto) => PostAsync<DiagnosticReportDto>("api/diagnostics", dto);
    public Task<bool> UpdateDiagnosticAsync(int id, DiagnosticReportEditDto dto) => PutAsync($"api/diagnostics/{id}", dto);
    public Task<DiagnosticReportDto> ConfirmDiagnosticAsync(int id) => PostAsync<DiagnosticReportDto>($"api/diagnostics/{id}/confirm", new { });
    public Task<bool> DeleteDiagnosticAsync(int id) => DeleteAsync($"api/diagnostics/{id}");

    // ---------- Audit + patient self-service ----------
    public Task<List<AuditEntryDto>> GetAuditAsync(string? username = null, string? path = null) =>
        GetListAsync<AuditEntryDto>("api/audit" + Query(("username", username), ("path", path)));
    public Task<PatientHistoryDto?> GetMyHistoryAsync() => GetOrNullAsync<PatientHistoryDto>("api/me/history");

    // ---------- Reports ----------
    public async Task<SummaryReportDto> GetSummaryAsync() =>
        (await GetOrNullAsync<SummaryReportDto>("api/reports/summary"))!;
    public Task<PatientHistoryDto?> GetPatientHistoryAsync(int id) =>
        GetOrNullAsync<PatientHistoryDto>($"api/reports/patients/{id}/history");

    // ---------- helpers ----------
    private async Task<List<T>> GetListAsync<T>(string url) =>
        await GetOrNullAsync<List<T>>(url) ?? new List<T>();

    private async Task<T?> GetOrNullAsync<T>(string url)
    {
        using var response = await _http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(Json);
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        using var response = await _http.PostAsJsonAsync(url, body, Json);
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private async Task<bool> PutAsync(string url, object body)
    {
        using var response = await _http.PutAsJsonAsync(url, body, Json);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        await EnsureSuccessAsync(response);
        return true;
    }

    private async Task<bool> DeleteAsync(string url)
    {
        using var response = await _http.DeleteAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        await EnsureSuccessAsync(response);
        return true;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync();
        var message = string.IsNullOrWhiteSpace(body) ? response.ReasonPhrase ?? "Request failed" : body.Trim('"');
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            message = "Your login has expired or this client's API key is wrong. Please log in again.";
        throw new ApiException(response.StatusCode, message);
    }

    private static string Query(params (string Key, string? Value)[] parts)
    {
        var present = parts.Where(p => !string.IsNullOrWhiteSpace(p.Value))
            .Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!)}").ToList();
        return present.Count == 0 ? "" : "?" + string.Join("&", present);
    }
}
