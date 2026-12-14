using Microsoft.EntityFrameworkCore;
using TrainTelemetry.Api.Domain.Entities;

namespace TrainTelemetry.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<TelemetryRecord> TelemetryRecords => Set<TelemetryRecord>();
    public DbSet<AdvisoryAlert> AdvisoryAlerts => Set<AdvisoryAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TelemetryRecord>(entity =>
        {
            entity.ToTable("telemetry_records");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TrainId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RouteSegment).IsRequired().HasMaxLength(100);
            entity.Property(e => e.DoorStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.BrakeStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.SignalAspect).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.RecommendedAction).HasConversion<string>().HasMaxLength(30);

            entity.HasIndex(e => new { e.TrainId, e.RecordedAtUtc });

            entity.HasMany(e => e.Alerts)
                .WithOne(a => a.TelemetryRecord)
                .HasForeignKey(a => a.TelemetryRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdvisoryAlert>(entity =>
        {
            entity.ToTable("advisory_alerts");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Code).IsRequired().HasMaxLength(60);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(300);
            entity.Property(e => e.Severity).HasConversion<string>().HasMaxLength(20);

            entity.HasIndex(e => new { e.Severity, e.CreatedAtUtc });
        });
    }
}
