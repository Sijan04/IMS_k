# Demo গাইড (বাংলায়) — ABC Healthcare IMS

## ১. আগে যা জানতেন, এখন যা বদলেছে

আগে আপনি MVC বানাতেন এভাবে:

```
Browser → MVC Controller → DbContext → Database
```

এখন মাঝখানে একটা **API** বসেছে:

```
Browser → MVC Controller → ImsApiClient (HttpClient) → IMS.Api Controller → Service → DbContext → Database
Console app ────────────────────────────────────────┘
```

- **IMS.Api** হলো "server" বা service। Database, সব নিয়ম (business logic) আর security এখানেই থাকে।
- **IMS.Web** (MVC) আর **IMS.ConsoleClient** হলো দুটো "client"। এদের কেউ সরাসরি database ছোঁয় না। এরা API-কে HTTP দিয়ে JSON পাঠায় আর JSON ফেরত পায়।
- **IMS.Shared** হলো দুই দিকের মধ্যে "চুক্তি" (contract): DTO class আর enum, দুই দিকেই এক জিনিস।

**Demo-তে বলার মতো কথা:** "নিয়মগুলো API-তে আছে, তাই যেকোনো client (web, console, ভবিষ্যতে mobile বা React) একই নিয়ম মানতে বাধ্য। Frontend বদলালেও server বদলাতে হয় না। এটাই service-oriented architecture।"

## ২. Brief-এর প্রতিটা চাহিদা কোথায় আছে (traceability)

| Brief-এর চাহিদা | কোথায় (code) |
|---|---|
| Patient ও staff account, numeric ID | `IMS.Api/Models/Patient.cs`, `Staff.cs`, `UserAccount.cs` |
| Add / delete patient ও staff | `PatientsController`, `StaffController` (API) + `PatientService`, `StaffService` |
| Image: MRI / CT / X-ray আর disease অনুযায়ী ভাগ | `MedicalImage.cs`, `Disease.cs`, `ImageService.cs`, `DiseasesController` |
| Workflow: upload → diagnosis | Image status (Uploaded → Reported → Diagnosed), `DiagnosticReportService.cs` |
| Staff report বানায় ও confirm করে | `DiagnosticReportsController` (`POST /api/diagnostics`, `.../confirm`) |
| Time-stamp দেওয়া task ও cost | `WorkflowTask.cs`, `WorkflowTaskService.cs` |
| মোট patient ও মোট cost | `ReportService.GetSummaryAsync` → `GET /api/reports/summary` |
| Patient history report (তারিখ অনুযায়ী) | `ReportService.GetPatientHistoryAsync` |
| Privacy ও confidentiality | JWT login (`AuthService`), role (`[Authorize(Roles=...)]`), `/api/me`, `AuditMiddleware` |
| বিভিন্ন client | `IMS.Web` (MVC), `IMS.ConsoleClient`, Swagger |

## ৩. প্রতিটা নতুন feature সহজ ভাষায়

**Login (JWT):** user username আর password দিলে API database-এ রাখা hashed password-এর সাথে মিলিয়ে দেখে। মিললে একটা signed "token" দেয়, যার ভেতরে user-এর role লেখা থাকে। এরপর প্রতিটা request-এ client এই token পাঠায় (`Authorization: Bearer ...`)। MVC token-টা নিজের encrypted login cookie-তে রেখে দেয়, আর `BearerTokenHandler` প্রতিটা API call-এ নিজে থেকে লাগিয়ে দেয়।

**Role:** API controller-এর উপরে লেখা থাকে, যেমন `[Authorize(Roles = "Doctor")]`। Role না মিললে API 403 ফেরত দেয়। MVC-তে শুধু button লুকানো থাকে, কিন্তু আসল পাহারা API-তে। (প্রশ্ন আসতে পারে: "কেউ যদি button ছাড়াই URL-এ request পাঠায়?" উত্তর: API তবুও আটকে দেবে।)

**Diagnostic report:**
1. Radiologist বা Doctor একটা **Draft** লেখেন। যিনি লেখেন, তিনিই author।
2. শুধু author draft edit করতে পারেন।
3. **অন্য একজন Doctor** confirm করেন (four-eyes check)। নিজের লেখা নিজে confirm করা যায় না।
4. Confirm হলে report lock হয়ে যায়, আর তার conclusion patient-এর Diagnosis-এ বসে যায়।
5. Confirmed report delete করা যায় না, কারণ এটা medical record।

**Disease list:** disease এখন খালি text না, একটা নির্দিষ্ট তালিকা (Lung cancer, Brain cancer, …)। Admin নতুন disease যোগ করতে পারেন। কোনো image-এ ব্যবহার হওয়া disease মোছা যায় না।

**Audit log:** প্রতিটা API call database-এ লেখা হয়: কে, কোন role, কোন client, কোন URL, কী ফল (200/403…)। Admin "Audit" page-এ দেখতে পারেন।

**Patient login:** patient শুধু নিজের record দেখেন (`/api/me/history`)। Patient-এর ID নেওয়া হয় token থেকে, URL থেকে না, তাই অন্যের ID বসিয়েও কারো record দেখা যায় না। আর patient শুধু confirmed diagnosis দেখেন, draft না।

## ৪. Demo-র ধাপ (প্রায় ১০ মিনিট)

চালু করা: Docker Desktop খুলুন → VS for Mac-এ "Api + Web" configuration দিয়ে ▶ চাপুন।

1. **Architecture দেখান (১ মিনিট):** Solution-এর ৪টা project দেখিয়ে উপরের ছবিটা বলুন।
2. **Swagger (১ মিনিট):** http://localhost:5100। সব endpoint দেখান। Token ছাড়া `GET /api/patients` চালালে 401 আসে, সেটা দেখান।
3. **Radiologist হিসেবে login** (`radiologist` / `Radio@123`): একটা image upload করুন (type + disease বেছে)। Image status "Uploaded"। তারপর "Write diagnostic report" দিয়ে draft লিখুন, status হবে "Reported"।
4. **Radiologist confirm করতে পারে না:** button নেই। আর API-ও আটকে দেয়।
5. **Doctor হিসেবে login** (`doctor` / `Doctor@123`): Reports → Draft খুলে "Confirm diagnosis" চাপুন। Patient-এর diagnosis বদলে যায়, image status হয় "Diagnosed"।
6. **Four-eyes:** doctor নিজে একটা draft লিখে confirm করার চেষ্টা করলে error আসে। তারপর `doctor2` দিয়ে confirm করুন।
7. **Dashboard:** মোট patient, মোট cost, image by type/disease, draft/confirmed report-এর সংখ্যা।
8. **Patient history report:** Patients → History → Print।
9. **Patient login** (`patient` / `Patient@123`): শুধু নিজের record আর confirmed diagnosis দেখা যায়। অন্য page খুললে "Access denied"।
10. **Admin login** (`admin` / `Admin@123`): Audit page-এ দেখান কে কখন কী দেখেছে, আর 403 লাল রঙে দেখায়।
11. **দ্বিতীয় client:** Terminal-এ console app চালান (`dotnet run --project IMS.ConsoleClient`), একই API থেকে একই data আসে।

## ৫. সম্ভাব্য প্রশ্ন ও উত্তর

- **Service-oriented কেন?** Logic এক জায়গায় (API), যেকোনো client ব্যবহার করতে পারে, আলাদা করে deploy বা scale করা যায়, cloud-এ নেওয়া সহজ।
- **Component আর interface কোথায়?** প্রতিটা service একটা interface-এর পেছনে (`IPatientService`, `IImageStorage`, …), আর `Program.cs`-এ dependency injection দিয়ে যুক্ত। যেমন `IImageStorage` বদলে local disk-এর জায়গায় Azure Blob বসানো যায়, বাকি code না বদলেই।
- **Storage?** SQL Server (Docker-এ), EF Core দিয়ে, migration সহ। Image file disk-এ, database-এ শুধু তার তথ্য।
- **Password কীভাবে রাখা?** Hash করে (`PasswordHasher`), plain text কখনো না।
- **Cloud-এ কীভাবে যাবে?** API আর Web আলাদা container বা App Service হবে, SQL Server হবে Azure SQL, image storage হবে Blob। Client-দের কিছু বদলাতে হবে না, শুধু API-র ঠিকানা বদলাবে।
