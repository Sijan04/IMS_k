// AI-generated: written with Claude (Anthropic). Not part of the CI7250 coursework submission.
using System.Text;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using System.Text.Json.Serialization;
using IMS.Api.Data;
using IMS.Api.Security;
using IMS.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Enums travel as text ("MRI", "Doctor") so every client can read them.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// SQL Server: connection string "ImsDb" is stored in user-secrets for development.
builder.Services.AddDbContext<ImsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ImsDb")));

// ---- Security: users log in and get a JWT token; [Authorize(Roles=...)] on controllers decides who may do what.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// ---- Business services (interface -> implementation). Controllers only know the interfaces.
builder.Services.AddSingleton<IImageStorage, LocalImageStorage>();
builder.Services.AddSingleton<IDicomProcessor, DicomProcessor>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IDiseaseService, DiseaseService>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<IWorkflowTaskService, WorkflowTaskService>();
builder.Services.AddScoped<IDiagnosticReportService, DiagnosticReportService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAuditService, AuditService>();

// ---- Swagger, with "Authorize" for both the client API key and the user's login token.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ABC Healthcare - Image Management API", Version = "v1" });
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Name = ApiKeyMiddleware.HeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Client application key (see ApiKeys in appsettings.Development.json)"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Token from POST /api/auth/login"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" } }, Array.Empty<string>() },
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();

// fo-dicom: render DICOM pixels into plain BGRA byte arrays (no extra imaging library needed).
new DicomSetupBuilder()
    .RegisterServices(s => s.AddFellowOakDicom().AddImageManager<RawImageManager>())
    .SkipValidation()
    .Build();

// Apply pending migrations at startup; in Development also create the demo logins.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ImsDbContext>();
    db.Database.Migrate();
    if (app.Environment.IsDevelopment())
        await DemoDataSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IAuthService>());
}

app.UseSwagger();
app.UseSwaggerUI(c => c.DocumentTitle = "IMS API");

// Request pipeline: audit (outermost, so it also records rejected calls) -> client key -> user token -> roles.
app.UseMiddleware<AuditMiddleware>();
app.UseMiddleware<ApiKeyMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTime.UtcNow })).AllowAnonymous();
app.MapControllers();

app.Run();
