using Microsoft.EntityFrameworkCore;
using ComplianceApi.Models;

namespace ComplianceApi.Data;

public class AlphaDbContext : DbContext
{
    public AlphaDbContext(DbContextOptions<AlphaDbContext> options) : base(options)
    {
    }

    public DbSet<CustomerProfile> CustomerProfiles { get; set; }
    public DbSet<AdverseMediaEvent> AdverseMediaEvents { get; set; }
    public DbSet<IngestionLog> IngestionLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Map to app schema
        modelBuilder.Entity<CustomerProfile>().ToTable("CustomerProfiles", "app");
        modelBuilder.Entity<CustomerProfile>().HasKey(c => c.CustomerId);
        modelBuilder.Entity<CustomerProfile>().HasIndex(c => c.CustomerNumber).IsUnique();
        modelBuilder.Entity<CustomerProfile>().HasIndex(c => c.ModifiedAt);
        modelBuilder.Entity<CustomerProfile>().Property(c => c.CustomerNumber).HasMaxLength(50);
        modelBuilder.Entity<CustomerProfile>().Property(c => c.Status).HasMaxLength(20);
        modelBuilder.Entity<CustomerProfile>().Property(c => c.ModifiedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Map to ingest schema
        modelBuilder.Entity<AdverseMediaEvent>().ToTable("AdverseMediaEvents", "ingest");
        modelBuilder.Entity<AdverseMediaEvent>().HasKey(e => e.EventId);
        modelBuilder.Entity<AdverseMediaEvent>().HasIndex(e => e.ExternalEventId).IsUnique();
        modelBuilder.Entity<AdverseMediaEvent>().HasIndex(e => e.CustomerNumber);
        modelBuilder.Entity<AdverseMediaEvent>().Property(e => e.ExternalEventId).HasMaxLength(100);
        modelBuilder.Entity<AdverseMediaEvent>().Property(e => e.CustomerNumber).HasMaxLength(50);
        modelBuilder.Entity<AdverseMediaEvent>().Property(e => e.EventType).HasMaxLength(50);
        modelBuilder.Entity<AdverseMediaEvent>().Property(e => e.Severity).HasMaxLength(20);
        modelBuilder.Entity<AdverseMediaEvent>().Property(e => e.ReceivedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<IngestionLog>().ToTable("IngestionLog", "ingest");
        modelBuilder.Entity<IngestionLog>().HasKey(l => l.IngestId);
        modelBuilder.Entity<IngestionLog>().Property(l => l.Mode).HasMaxLength(20);
        modelBuilder.Entity<IngestionLog>().Property(l => l.Status).HasMaxLength(20);
        modelBuilder.Entity<IngestionLog>().Property(l => l.StartedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}

