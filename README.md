# ABC Healthcare - Image Management System (practice project)

> **Note on authorship:** this project was largely written with Claude (Anthropic's AI assistant).
> It is a personal practice/learning project and is **not** the CI7250 coursework submission.
> Files written or changed by the AI say so in a header comment.

Service-oriented prototype: one server-side service (Web API) that owns the data and business
logic, and several independent clients that use it over HTTP/JSON.

```
 ┌──────────────┐   HTTP + JSON    ┌──────────────────────┐   EF Core   ┌─────────────────────┐
 │ IMS.Web      │ ───────────────▶ │ IMS.Api              │ ──────────▶ │ SQL Server 2022      │
 │ (MVC client) │   X-Api-Key      │ (ASP.NET Core Web    │             │ (Docker: mssql,      │
 └──────────────┘                  │  API, Swagger)       │             │  DB IMS_Dev)         │
 ┌──────────────┐                  │  Services layer      │ ──────────▶ │ ImageStore/ (files)  │
 │ IMS.Console- │ ───────────────▶ │  Controllers         │             └─────────────────────┘
 │ Client       │                  └──────────────────────┘
 └──────────────┘          both clients share DTOs from IMS.Shared
```

| Project | Role |
|---|---|
| `IMS.Shared` | Class library: DTOs (data contracts) and enums shared by server and clients |
| `IMS.Api` | The service. EF Core + SQL Server, business services, REST controllers, Swagger, API-key check |
| `IMS.Web` | ASP.NET Core MVC client. No database access; calls the API through `ImsApiClient` (typed `HttpClient`) |
| `IMS.ConsoleClient` | A second client (terminal) showing that any program can use the same service |

## Features (mapped to the brief)

- **Patients / medical staff** with numeric IDs; add, edit, delete, search (`/api/patients`, `/api/staff`).
- **Images** uploaded per patient, classified by **type** (X-ray, CT, MRI, Ultrasound) and **disease** from a fixed list (`/api/diseases`); filter by both (`/api/images?type=MRI&diseaseId=2`). Each image shows its workflow status: Uploaded → Reported → Diagnosed.
- **Diagnostic reports** (`/api/diagnostics`): a Radiologist or Doctor writes a **Draft**; a **different Doctor confirms** it (four-eyes check). A confirmed report is locked and its conclusion becomes the patient's diagnosis.
- **Workflow tasks**: time-stamped (created / completed automatically), with a **cost**, assigned to staff and optionally linked to an image (`/api/tasks`).
- **Totals**: number of patients, staff, images, tasks and **total cost**, cost per patient (`/api/reports/summary`).
- **Patient history report**: details, images and tasks in date order with total cost (`/api/reports/patients/{id}/history`), printable in the web client.
- **Accounts and privacy**: patients and staff can have a login (`POST /api/auth/login` returns a JWT). Role-based permissions on every endpoint; patients only see their own record via `/api/me`. Every API call is written to an **audit log** (`/api/audit`, admin only). Each client application also has its own API key (`X-Api-Key`). Image files are stored under random names and only served through the API; passwords are stored hashed.

## DICOM images

- Upload `.dcm` files on the Images page (or `POST /api/images`). The API opens them with
  **fo-dicom 5.2.6** and rejects anything that is not valid DICOM or has no pixel data.
- The image type comes from the file's **Modality (0008,0060)** tag: `MR` → MRI, `CT` → CT,
  `CR/DX/DR/XA/RF/MG/...` → X-ray, `US` → Ultrasound. Other modalities keep the type chosen in the form.
- **Privacy:** before the file is stored, identifying tags (patient name, birth date, address, phone,
  other IDs, referring/performing physician, institution, accession number, ...) are removed.
  `PatientID` becomes `IMS-<patient id>` and `PatientIdentityRemoved` is set to `YES`.
  The IMS patient record is the only place a name is kept.
- **Preview:** the first frame is rendered with fo-dicom's built-in `RawImageManager` and written as
  PNG by a small encoder in `Services/PngWriter.cs`. No ImageSharp/System.Drawing is used
  (the ImageSharp version pulled in by `fo-dicom.Imaging.ImageSharp` has known security advisories).
  Compressed transfer syntaxes (e.g. JPEG 2000) need extra codecs, so those files are stored without a preview.
- Endpoints: `GET /api/images/{id}/preview`, `GET /api/images/{id}/dicom-tags` (non-identifying tags only),
  `GET /api/me/images/{id}/preview` for patients.
- Test only with generated or de-identified sample files, never real patient scans.

## Who may do what

| Action | Admin | Doctor | Radiologist | Nurse | Technician | Patient |
|---|---|---|---|---|---|---|
| View patients, images, tasks, reports | ✓ | ✓ | ✓ | ✓ | ✓ | own record only |
| Add / edit patient | ✓ | ✓ | | ✓ | | |
| Delete patient, manage staff, diseases, audit | ✓ | | | | | |
| Upload image | ✓ | ✓ | ✓ | | ✓ | |
| Write draft diagnostic report | | ✓ | ✓ | | | |
| Confirm report (not your own) | | ✓ | | | | |

## Demo logins (Development only, created at API start-up)

| Username | Password | Role |
|---|---|---|
| admin | Admin@123 | Administrator |
| doctor | Doctor@123 | Doctor (Dr. Imran Ahmed) |
| doctor2 | Doctor@123 | Doctor (Dr. Sara Khan) |
| radiologist | Radio@123 | Radiologist (Dr. Ayesha Rahman) |
| patient | Patient@123 | Patient (first patient) |

## API endpoints

| Method | URL | Purpose |
|---|---|---|
| POST | `/api/auth/login` | log in, returns JWT token |
| GET/POST | `/api/patients` | list (`?search=`) / create (optional Username/Password) |
| GET/PUT/DELETE | `/api/patients/{id}` | read / update / delete (also deletes images + tasks) |
| GET/POST | `/api/staff` | list / create |
| GET/PUT/DELETE | `/api/staff/{id}` | read / update / delete |
| GET | `/api/images?patientId=&type=&disease=` | search images |
| POST | `/api/images` | upload (multipart: file, PatientId, ImageType, DiseaseId, Description) |
| GET | `/api/images/{id}/file` | download image bytes |
| DELETE | `/api/images/{id}` | delete |
| GET/POST | `/api/tasks?patientId=&staffId=&state=` | list / create |
| PUT/DELETE | `/api/tasks/{id}` | update (Completed stamps time) / delete |
| GET/POST/DELETE | `/api/diseases` | disease list (add/remove: admin) |
| GET/POST | `/api/diagnostics?patientId=&status=` | list / create draft |
| PUT/DELETE | `/api/diagnostics/{id}` | edit / delete draft (author) |
| POST | `/api/diagnostics/{id}/confirm` | confirm (a different Doctor) |
| GET | `/api/me/history`, `/api/me/images/{id}/file` | patient's own record |
| GET | `/api/audit?username=&path=` | audit trail (admin) |
| GET | `/api/reports/summary` | totals |
| GET | `/api/reports/patients/{id}/history` | patient history |

## Running

1. Start Docker Desktop (SQL Server container `mssql` must be running).
2. Run **IMS.Api** (http://localhost:5100, opens Swagger). It applies database migrations at startup.
3. Run **IMS.Web** (http://localhost:5008).
4. Optional: run **IMS.ConsoleClient** in a terminal: `dotnet run --project IMS.ConsoleClient`.

The connection string `ConnectionStrings:ImsDb` is in user-secrets (shared ID by IMS.Api).
Development API keys and the JWT signing key are in `IMS.Api/appsettings.Development.json`.
In Swagger: click **Authorize**, enter `dev-console-client-key` as ApiKey, call `POST /api/auth/login`,
then click **Authorize** again and paste the returned token as Bearer.

Database migrations now live in IMS.Api: `dotnet ef migrations add <Name> --project IMS.Api`.
