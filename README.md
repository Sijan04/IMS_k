# ABC Healthcare - Image Management System (CI7250)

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
- **Images** uploaded per patient, classified by **type** (X-ray, CT, MRI, Ultrasound) and **disease**; filter by both (`/api/images?type=MRI&disease=tumour`).
- **Workflow tasks**: time-stamped (created / completed automatically), with a **cost**, assigned to staff and optionally linked to an image (`/api/tasks`).
- **Totals**: number of patients, staff, images, tasks and **total cost**, cost per patient (`/api/reports/summary`).
- **Patient history report**: details, images and tasks in date order with total cost (`/api/reports/patients/{id}/history`), printable in the web client.
- **Privacy**: each client has its own API key (`X-Api-Key`); unknown clients get 401 and are logged. Image files are stored under random names and only served through the API; internal fields never leave the server.

## API endpoints

| Method | URL | Purpose |
|---|---|---|
| GET/POST | `/api/patients` | list (`?search=`) / create |
| GET/PUT/DELETE | `/api/patients/{id}` | read / update / delete (also deletes images + tasks) |
| GET/POST | `/api/staff` | list / create |
| GET/PUT/DELETE | `/api/staff/{id}` | read / update / delete |
| GET | `/api/images?patientId=&type=&disease=` | search images |
| POST | `/api/images` | upload (multipart: file, PatientId, ImageType, Disease, Description) |
| GET | `/api/images/{id}/file` | download image bytes |
| DELETE | `/api/images/{id}` | delete |
| GET/POST | `/api/tasks?patientId=&staffId=&state=` | list / create |
| PUT/DELETE | `/api/tasks/{id}` | update (Completed stamps time) / delete |
| GET | `/api/reports/summary` | totals |
| GET | `/api/reports/patients/{id}/history` | patient history |

## Running

1. Start Docker Desktop (SQL Server container `mssql` must be running).
2. Run **IMS.Api** (http://localhost:5100, opens Swagger). It applies database migrations at startup.
3. Run **IMS.Web** (http://localhost:5008).
4. Optional: run **IMS.ConsoleClient** in a terminal: `dotnet run --project IMS.ConsoleClient`.

The connection string `ConnectionStrings:ImsDb` is in user-secrets (shared ID by IMS.Api).
Development API keys are in `IMS.Api/appsettings.Development.json`; in Swagger click **Authorize** and
enter `dev-console-client-key`.

Database migrations now live in IMS.Api: `dotnet ef migrations add <Name> --project IMS.Api`.
