namespace IMS.Shared.Dtos;

// System-wide totals for the dashboard.
public class SummaryReportDto
{
    public int TotalPatients { get; set; }
    public int TotalStaff { get; set; }
    public int TotalImages { get; set; }
    public int TotalTasks { get; set; }
    public int OpenTasks { get; set; }
    public int DraftReports { get; set; }
    public int ConfirmedReports { get; set; }
    public decimal TotalCost { get; set; }
    public Dictionary<string, int> ImagesByType { get; set; } = new();
    public Dictionary<string, int> ImagesByDisease { get; set; } = new();
    public List<PatientCostDto> CostPerPatient { get; set; } = new();
}

public class PatientCostDto
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int TaskCount { get; set; }
    public decimal TotalCost { get; set; }
}

// Full history of one patient: details, images and workflow tasks.
public class PatientHistoryDto
{
    public PatientDto Patient { get; set; } = new();
    public List<ImageDto> Images { get; set; } = new();
    public List<WorkflowTaskDto> Tasks { get; set; } = new();
    public List<DiagnosticReportDto> Reports { get; set; } = new();
    public decimal TotalCost { get; set; }
    public DateTime GeneratedAt { get; set; }
}
