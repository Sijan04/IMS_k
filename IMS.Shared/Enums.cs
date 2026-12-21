namespace IMS.Shared;

// Imaging modality of a medical image.
public enum ImageType
{
    XRay = 1,
    CT = 2,
    MRI = 3,
    Ultrasound = 4
}

// Job role of a member of medical staff.
public enum StaffRole
{
    Doctor = 1,
    Radiologist = 2,
    Nurse = 3,
    Technician = 4,
    Administrator = 5
}

// Progress of a workflow task.
public enum TaskState
{
    Pending = 1,
    InProgress = 2,
    Completed = 3
}

// Life-cycle of a diagnostic report: a radiologist/doctor writes a draft, a doctor confirms it.
public enum ReportStatus
{
    Draft = 1,
    Confirmed = 2
}

// Where an image is in the workflow "upload -> report -> confirmed diagnosis".
public enum ImageStatus
{
    Uploaded = 1,
    Reported = 2,
    Diagnosed = 3
}

// Role names used for login and permissions (same text as StaffRole, plus Patient).
public static class AppRoles
{
    public const string Administrator = nameof(StaffRole.Administrator);
    public const string Doctor = nameof(StaffRole.Doctor);
    public const string Radiologist = nameof(StaffRole.Radiologist);
    public const string Nurse = nameof(StaffRole.Nurse);
    public const string Technician = nameof(StaffRole.Technician);
    public const string Patient = "Patient";

    // Handy groups for [Authorize(Roles = ...)]
    public const string AllStaff = "Administrator,Doctor,Radiologist,Nurse,Technician";
    public const string Clinicians = "Doctor,Radiologist";
}
