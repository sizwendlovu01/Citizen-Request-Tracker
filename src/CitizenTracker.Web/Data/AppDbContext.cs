using CitizenTracker.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CitizenTracker.Web.Data;

// IdentityDbContext adds the user, role and login tables that ASP.NET Core Identity needs,
// so accounts and service requests live in the same SQLite database.
public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<StatusHistory> StatusHistory => Set<StatusHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Must run first: it configures the Identity tables.
        base.OnModelCreating(builder);

        builder.Entity<ServiceRequest>(entity =>
        {
            // The database itself refuses a duplicate reference number, even if the code had a bug.
            entity.HasIndex(r => r.ReferenceNumber).IsUnique();

            // The dashboard filters by status and sorts by date, so index both.
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.CreatedAt);

            // Store enums as text ("InProgress") instead of numbers (2), so the data is readable in DB Browser.
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(r => r.Category).HasConversion<string>().HasMaxLength(30);

            // If a citizen account is ever deleted, keep the request and just clear the link.
            entity.HasOne(r => r.CitizenUser)
                  .WithMany()
                  .HasForeignKey(r => r.CitizenUserId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Restrict: the database won't delete a request that has history, which protects the audit trail.
            entity.HasMany(r => r.History)
                  .WithOne(h => h.ServiceRequest)
                  .HasForeignKey(h => h.ServiceRequestId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StatusHistory>(entity =>
        {
            entity.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(20);
        });
    }
}
