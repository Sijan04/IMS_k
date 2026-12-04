using IMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace IMS.Web.Data;

// Database context for the Image Management System.
public class ImsDbContext : DbContext
{
    public ImsDbContext(DbContextOptions<ImsDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
}
