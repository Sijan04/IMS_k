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
