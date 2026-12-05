using ConfigMaster.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigMaster.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();

    public DbSet<ConfigEntry> ConfigEntries => Set<ConfigEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(project => project.Id);
            entity.Property(project => project.Name).IsRequired().HasMaxLength(100);
            entity.Property(project => project.Description).IsRequired().HasMaxLength(1000);
            entity.Property(project => project.CreatedAt).IsRequired();

            entity
                .HasMany(project => project.FeatureFlags)
                .WithOne(flag => flag.Project)
                .HasForeignKey(flag => flag.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasMany(project => project.ConfigEntries)
                .WithOne(entry => entry.Project)
                .HasForeignKey(entry => entry.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(SeedData.Projects);
        });

        modelBuilder.Entity<FeatureFlag>(entity =>
        {
            entity.HasKey(flag => flag.Id);
            entity.Property(flag => flag.Key).IsRequired().HasMaxLength(64);
            entity.Property(flag => flag.Description).IsRequired().HasMaxLength(500);
            entity.Property(flag => flag.CreatedAt).IsRequired();
            entity.HasIndex(flag => new { flag.ProjectId, flag.Key }).IsUnique();

            entity
                .HasOne(flag => flag.Project)
                .WithMany(project => project.FeatureFlags)
                .HasForeignKey(flag => flag.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(SeedData.FeatureFlags);
        });

        modelBuilder.Entity<ConfigEntry>(entity =>
        {
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Key).IsRequired().HasMaxLength(64);
            entity.Property(entry => entry.Value).IsRequired().HasMaxLength(4096);
            entity.Property(entry => entry.CreatedAt).IsRequired();
            entity.HasIndex(entry => new { entry.ProjectId, entry.Key }).IsUnique();

            entity
                .HasOne(entry => entry.Project)
                .WithMany(project => project.ConfigEntries)
                .HasForeignKey(entry => entry.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(SeedData.ConfigEntries);
        });
    }
}
