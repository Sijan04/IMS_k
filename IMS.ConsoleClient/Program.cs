// IMS.ConsoleClient: a second, independent client of IMS.Api.
// It shows that any program (not only the web site) can use the same service over HTTP.
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IMS.Shared.Dtos;

CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-GB");
Console.OutputEncoding = System.Text.Encoding.UTF8;

var baseUrl = Environment.GetEnvironmentVariable("IMS_API_URL") ?? "http://localhost:5100/";
var apiKey = Environment.GetEnvironmentVariable("IMS_API_KEY") ?? "dev-console-client-key";

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
http.DefaultRequestHeaders.Add("X-Api-Key", apiKey);

Console.WriteLine("ABC Healthcare IMS - console client");
Console.WriteLine($"API: {baseUrl}");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1) Summary report   2) List patients   3) Patient history");
    Console.WriteLine("4) List staff       5) Add patient     0) Exit");
    Console.Write("> ");
    var choice = Console.ReadLine()?.Trim();
    if (choice is null or "0") break;

    try
    {
        switch (choice)
        {
            case "1": await ShowSummary(); break;
            case "2": await ListPatients(); break;
            case "3": await ShowHistory(); break;
            case "4": await ListStaff(); break;
            case "5": await AddPatient(); break;
            default: Console.WriteLine("Unknown option."); break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Could not reach the API ({ex.Message}). Is IMS.Api running?");
    }
}

async Task ShowSummary()
{
    var s = await http.GetFromJsonAsync<SummaryReportDto>("api/reports/summary", json);
    if (s is null) return;
    Console.WriteLine($"Patients: {s.TotalPatients}  Staff: {s.TotalStaff}  Images: {s.TotalImages}  Tasks: {s.TotalTasks} ({s.OpenTasks} open)");
    Console.WriteLine($"Total cost: {s.TotalCost:C}");
    foreach (var (type, count) in s.ImagesByType) Console.WriteLine($"  {type,-12} {count}");
}

async Task ListPatients()
{
    var list = await http.GetFromJsonAsync<List<PatientDto>>("api/patients", json) ?? new();
    Console.WriteLine($"{"ID",4}  {"Name",-25} {"Registered",-16}");
    foreach (var p in list)
        Console.WriteLine($"{p.Id,4}  {p.FullName,-25} {p.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}");
    Console.WriteLine($"Total: {list.Count}");
}

async Task ShowHistory()
{
    Console.Write("Patient ID: ");
    if (!int.TryParse(Console.ReadLine(), out var id)) return;
    var response = await http.GetAsync($"api/reports/patients/{id}/history");
    if (!response.IsSuccessStatusCode) { Console.WriteLine($"Not found ({(int)response.StatusCode})."); return; }
    var h = (await response.Content.ReadFromJsonAsync<PatientHistoryDto>(json))!;
    Console.WriteLine($"{h.Patient.Id} - {h.Patient.FullName}, {h.Patient.Address}");
    Console.WriteLine("Images:");
    foreach (var i in h.Images) Console.WriteLine($"  [{i.UploadedAt.ToLocalTime():yyyy-MM-dd HH:mm}] {i.ImageType} - {i.Disease}");
    Console.WriteLine("Tasks:");
    foreach (var t in h.Tasks) Console.WriteLine($"  [{t.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}] {t.Title} ({t.State}) {t.Cost:C} {t.StaffName}");
    Console.WriteLine($"Total cost: {h.TotalCost:C}");
}

async Task ListStaff()
{
    var list = await http.GetFromJsonAsync<List<StaffDto>>("api/staff", json) ?? new();
    foreach (var s in list) Console.WriteLine($"{s.Id,4}  {s.FullName,-25} {s.Role,-14} {s.Department}");
    Console.WriteLine($"Total: {list.Count}");
}

async Task AddPatient()
{
    Console.Write("Full name: "); var name = Console.ReadLine() ?? "";
    Console.Write("Address: "); var address = Console.ReadLine() ?? "";
    var response = await http.PostAsJsonAsync("api/patients", new PatientDto { FullName = name, Address = address }, json);
    if (response.IsSuccessStatusCode)
    {
        var created = await response.Content.ReadFromJsonAsync<PatientDto>(json);
        Console.WriteLine($"Created patient ID {created!.Id}.");
    }
    else Console.WriteLine($"Failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
}
