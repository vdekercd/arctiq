using Arctiq.API.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Data;

public class ArctiqDbContext : DbContext
{
    public ArctiqDbContext(DbContextOptions<ArctiqDbContext> options) : base(options) { }

    public DbSet<Repository> Repositories => Set<Repository>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<RunCaseResult> RunCaseResults => Set<RunCaseResult>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<SkillVersion> SkillVersions => Set<SkillVersion>();
    public DbSet<EvalSuite> EvalSuites => Set<EvalSuite>();
    public DbSet<EvalCase> EvalCases => Set<EvalCase>();
    public DbSet<Assertion> Assertions => Set<Assertion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Provider>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.ProviderType).HasMaxLength(30);
            e.Property(p => p.Status).HasMaxLength(20).HasDefaultValue(ProviderStatus.Pending);
            e.Property(p => p.StatusMessage).HasMaxLength(500);
        });

        modelBuilder.Entity<RunCaseResult>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasMaxLength(20).HasDefaultValue(CaseResultStatus.Pending);
            e.HasOne(r => r.Run).WithMany().HasForeignKey(r => r.RunId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Case).WithMany().HasForeignKey(r => r.CaseId);
            e.HasIndex(r => new { r.RunId, r.CaseId }).IsUnique();
        });

        modelBuilder.Entity<Run>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasMaxLength(20).HasDefaultValue(RunStatus.Draft);
            e.Property(r => r.Model).HasMaxLength(100);
            e.HasOne(r => r.Skill).WithMany().HasForeignKey(r => r.SkillId);
            e.HasOne(r => r.Provider).WithMany().HasForeignKey(r => r.ProviderId);
        });

        modelBuilder.Entity<Repository>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Provider).HasMaxLength(20);
            e.Property(r => r.Status).HasMaxLength(20).HasDefaultValue(RepositoryStatus.Pending);
            e.Property(r => r.DefaultBranch).HasDefaultValue("main");
            e.HasIndex(r => r.Provider);
            e.HasIndex(r => r.Url).IsUnique();
        });

        modelBuilder.Entity<Skill>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => new { s.RepositoryId, s.Slug }).IsUnique();
            e.HasOne(s => s.Repository).WithMany().HasForeignKey(s => s.RepositoryId);
        });

        modelBuilder.Entity<SkillVersion>(e =>
        {
            e.HasKey(v => v.Id);
            e.HasIndex(v => new { v.SkillId, v.VersionNumber }).IsUnique();
            e.HasOne(v => v.Skill).WithMany(s => s.Versions).HasForeignKey(v => v.SkillId);
        });

        modelBuilder.Entity<EvalSuite>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.SkillId).IsUnique();
            e.HasOne(s => s.Skill).WithOne(sk => sk.EvalSuite).HasForeignKey<EvalSuite>(s => s.SkillId);
        });

        modelBuilder.Entity<EvalCase>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasOne(c => c.Suite).WithMany(s => s.Cases).HasForeignKey(c => c.SuiteId);
        });

        modelBuilder.Entity<Assertion>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasOne(a => a.Case).WithMany(c => c.Assertions).HasForeignKey(a => a.CaseId);
        });
    }

    public override int SaveChanges()
    {
        TouchTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        TouchTimestamps();
        return base.SaveChangesAsync(ct);
    }

    private void TouchTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<ITimestamped>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
