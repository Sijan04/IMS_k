namespace IMS.Shared;

public enum ImageType
{
    XRay = 1,
    CT = 2,
    MRI = 3,
    Ultrasound = 4
}

public enum StaffRole
{
    Doctor = 1,
    Radiologist = 2,
    Nurse = 3,
    Technician = 4,
    Administrator = 5
}

public enum TaskState
{
    Pending = 1,
    InProgress = 2,
    Completed = 3
}

public enum ReportStatus
{
    Draft = 1,
    Confirmed = 2
}

public enum ImageStatus
{
    Uploaded = 1,
    Reported = 2,
    Diagnosed = 3
}

public static class AppRoles
{
    public const string Administrator = nameof(StaffRole.Administrator);
    public const string Doctor = nameof(StaffRole.Doctor);
    public const string Radiologist = nameof(StaffRole.Radiologist);
    public const string Nurse = nameof(StaffRole.Nurse);
    public const string Technician = nameof(StaffRole.Technician);
    public const string Patient = "Patient";

    public const string AllStaff = "Administrator,Doctor,Radiologist,Nurse,Technician";
    public const string Clinicians = "Doctor,Radiologist";
}
