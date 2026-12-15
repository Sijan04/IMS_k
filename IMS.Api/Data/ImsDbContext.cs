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

        modelBuilder.Entity<MedicalImage>().HasIndex(i => new { i.ImageType, i.Disease });
    }
}
