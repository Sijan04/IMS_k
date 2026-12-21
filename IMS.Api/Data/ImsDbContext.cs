using IMS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Api.Data;

// Database context for the Image Management System. Only the API talks to the database.
public class ImsDbContext : DbContext
{
    public ImsDbContext(DbContextOptions<ImsDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<MedicalImage> Images => Set<MedicalImage>();
    public DbSet<WorkflowTask> Tasks => Set<WorkflowTask>();
    public DbSet<Disease> Diseases => Set<Disease>();
    public DbSet<DiagnosticReport> DiagnosticReports => Set<DiagnosticReport>();
    public DbSet<UserAccount> Accounts => Set<UserAccount>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Deleting a patient removes their images and tasks.
        modelBuilder.Entity<MedicalImage>()
            .HasOne(i => i.Patient).WithMany(p => p.Images)
            .HasForeignKey(i => i.PatientId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<WorkflowTask>()
            .HasOne(t => t.Patient).WithMany(p => p.Tasks)
            .HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Cascade);

        // Deleting a staff member keeps their tasks but clears the assignment.
        modelBuilder.Entity<WorkflowTask>()
            .HasOne(t => t.Staff).WithMany(s => s.Tasks)
            .HasForeignKey(t => t.StaffId).OnDelete(DeleteBehavior.SetNull);

        // Deleting an image keeps linked tasks; ImageService clears the link first
        // (SQL Server does not allow a second cascade path from Patients to Tasks).

        modelBuilder.Entity<WorkflowTask>()
            .HasOne(t => t.Image).WithMany()
            .HasForeignKey(t => t.ImageId).OnDelete(DeleteBehavior.NoAction);

        // Store enums as readable text in the database.
        modelBuilder.Entity<Staff>().Property(s => s.Role).HasConversion<string>().HasMaxLength(30);
        modelBuilder.Entity<MedicalImage>().Property(i => i.ImageType).HasConversion<string>().HasMaxLength(30);
        modelBuilder.Entity<WorkflowTask>().Property(t => t.State).HasConversion<string>().HasMaxLength(30);

        modelBuilder.Entity<MedicalImage>().HasIndex(i => i.ImageType);

        // Disease list: an image must point to a known disease; a disease in use cannot be deleted.
        modelBuilder.Entity<MedicalImage>()
            .HasOne(i => i.Disease).WithMany(d => d.Images)
            .HasForeignKey(i => i.DiseaseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Disease>().HasIndex(d => d.Name).IsUnique();
        modelBuilder.Entity<Disease>().HasData(
            new Disease { Id = 1, Name = "Lung cancer", Description = "Malignant tumour of the lung" },
            new Disease { Id = 2, Name = "Brain cancer", Description = "Malignant tumour of the brain" },
            new Disease { Id = 3, Name = "Breast cancer" },
            new Disease { Id = 4, Name = "Pneumonia" },
            new Disease { Id = 5, Name = "Tuberculosis" },
            new Disease { Id = 6, Name = "Stroke" },
            new Disease { Id = 7, Name = "Fracture" },
            new Disease { Id = 8, Name = "Other / undiagnosed" });

        // Diagnostic reports: removed with the patient; author/confirmer/image links must not cascade
        // (SQL Server allows only one cascade path), so the services handle those cases.
        modelBuilder.Entity<DiagnosticReport>()
            .HasOne(r => r.Patient).WithMany(p => p.Reports)
            .HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DiagnosticReport>()
            .HasOne(r => r.Image).WithMany()
            .HasForeignKey(r => r.ImageId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<DiagnosticReport>()
            .HasOne(r => r.Author).WithMany()
            .HasForeignKey(r => r.AuthorStaffId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<DiagnosticReport>()
            .HasOne(r => r.ConfirmedBy).WithMany()
            .HasForeignKey(r => r.ConfirmedByStaffId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<DiagnosticReport>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        // Accounts: unique username; removed together with their staff member / patient.
        modelBuilder.Entity<UserAccount>().HasIndex(a => a.Username).IsUnique();
        modelBuilder.Entity<UserAccount>()
            .HasOne(a => a.Staff).WithMany()
            .HasForeignKey(a => a.StaffId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserAccount>()
            .HasOne(a => a.Patient).WithMany()
            .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AuditLog>().HasIndex(a => a.Time);
    }
}
