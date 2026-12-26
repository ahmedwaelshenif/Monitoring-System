using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<DashboardAccount, IdentityRole<int>, int>
{
    public DbSet<DashboardAccount> DashboardAccounts { get; set; }
    public DbSet<Visitor> Visitors { get; set; }
    public DbSet<Registration_Request> Registration_Requests { get; set; }
    public DbSet<Lab> Labs { get; set; }
    public DbSet<EntryLog> EntryLogs { get; set; }
    public DbSet<Warning> Warnings { get; set; }
    public DbSet<LogRotationConfig> LogRotationConfigs { get; set; }
    public DbSet<Camera> Cameras { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Preserve existing table name and foreign-key relationships for DashboardAccount.
        modelBuilder.Entity<DashboardAccount>(entity =>
        {
            entity.ToTable("DashboardAccounts");

            entity.Property(a => a.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(a => a.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(a => a.NormalizedEmail)
                .HasMaxLength(256);

            entity.Property(a => a.UserName)
                .HasMaxLength(256);

            entity.Property(a => a.NormalizedUserName)
                .HasMaxLength(256);

            entity.HasIndex(a => a.Email)
                .IsUnique();

            entity.HasIndex(a => a.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("EmailIndex")
                .HasFilter("[NormalizedEmail] IS NOT NULL");

            entity.HasIndex(a => a.IsActive);

            entity.HasMany(a => a.Labs)
                .WithMany(l => l.AccessAccounts)
                .UsingEntity<Dictionary<string, object>>(
                    "DashboardAccountLab",
                    j => j.HasOne<Lab>().WithMany().HasForeignKey("LabsId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<DashboardAccount>().WithMany().HasForeignKey("AccessAccountsId").OnDelete(DeleteBehavior.Cascade),
                    j =>
                    {
                        j.HasKey("AccessAccountsId", "LabsId");
                        j.ToTable("DashboardAccountLab");
                    });
        });

        // Keep visitor unique identities even when deactivated.
        modelBuilder.Entity<Visitor>()
            .HasIndex(visitor => visitor.MemberId)
            .IsUnique();
        modelBuilder.Entity<Visitor>()
            .HasIndex(visitor => visitor.Email)
            .IsUnique();

        // Keep active registration submissions unique, but allow historical records.
        modelBuilder.Entity<Registration_Request>()
            .HasIndex(request => request.MemberId)
            .IsUnique()
            .HasFilter("[status] = 0");
        modelBuilder.Entity<Registration_Request>()
            .HasIndex(request => request.Email)
            .IsUnique()
            .HasFilter("[status] = 0");

        modelBuilder.Entity<EntryLog>()
            .HasOne(e => e.Visitor)
            .WithMany()
            .HasForeignKey(e => e.VisitorId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<EntryLog>()
            .HasOne(e => e.Lab)
            .WithMany()
            .HasForeignKey(e => e.LabId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Warning>()
            .HasOne(w => w.Lab)
            .WithMany()
            .HasForeignKey(w => w.LabId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Camera>()
            .HasOne(c => c.Lab)
            .WithMany(l => l.Cameras)
            .HasForeignKey(c => c.LabId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Camera>()
            .HasIndex(c => c.FrigateName)
            .IsUnique();

        modelBuilder.Entity<Camera>()
            .HasIndex(c => new { c.LabId, c.Channel })
            .IsUnique();
    }
}
