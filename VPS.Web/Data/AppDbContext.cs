using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Models;

namespace VPS.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<WorkType> WorkTypes => Set<WorkType>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<StageTemplate> StageTemplates => Set<StageTemplate>();
    public DbSet<ProjectStage> ProjectStages => Set<ProjectStage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkType>(e =>
        {
            e.ToTable("work_type");
            e.HasKey(x => x.WorkTypeId);
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Worker>(e =>
        {
            e.ToTable("worker");
            e.HasKey(x => x.WorkerId);
            e.Property(x => x.FullName).HasMaxLength(150);
            e.Property(x => x.Position).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.EmploymentStatus).HasMaxLength(30);
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.UserId);
            e.Property(x => x.Login).HasMaxLength(50);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.Role).HasMaxLength(20);
            e.HasIndex(x => x.Login).IsUnique();

            e.HasOne(x => x.Worker)
                .WithMany(w => w.Users)
                .HasForeignKey(x => x.WorkerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Request>(e =>
        {
            e.ToTable("request");
            e.HasKey(x => x.RequestId);
            e.Property(x => x.ApplicantType).HasMaxLength(20);
            e.Property(x => x.ApplicantName).HasMaxLength(200);
            e.Property(x => x.ContactPerson).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.ObjectAddress).HasMaxLength(300);
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.RejectReason).HasMaxLength(500);
            e.HasIndex(x => x.Status);

            e.HasOne(x => x.WorkType)
                .WithMany(w => w.Requests)
                .HasForeignKey(x => x.WorkTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ProcessedByUser)
                .WithMany()
                .HasForeignKey(x => x.ProcessedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.ToTable("project");
            e.HasKey(x => x.ProjectId);
            e.Property(x => x.Status).HasMaxLength(20);

            // 1:1 с заявкой: уникальный индекс не даст создать второй проект для одной заявки
            e.HasOne(x => x.Request)
                .WithOne(r => r.Project)
                .HasForeignKey<Project>(x => x.RequestId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.RequestId).IsUnique();

            e.HasOne(x => x.Foreman)
                .WithMany(w => w.Projects)
                .HasForeignKey(x => x.ForemanId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<StageTemplate>(e =>
        {
            e.ToTable("stage_template");
            e.HasKey(x => x.TemplateId);
            e.Property(x => x.Name).HasMaxLength(150);
            e.HasIndex(x => new { x.WorkTypeId, x.OrderNumber }).IsUnique();

            e.HasOne(x => x.WorkType)
                .WithMany(w => w.StageTemplates)
                .HasForeignKey(x => x.WorkTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectStage>(e =>
        {
            e.ToTable("project_stage");
            e.HasKey(x => x.StageId);
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Status).HasMaxLength(20);
            e.HasIndex(x => new { x.ProjectId, x.OrderNumber }).IsUnique();

            e.HasOne(x => x.Project)
                .WithMany(p => p.Stages)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Имена колонок в snake_case: ProcessedByUserId -> processed_by_user_id
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }
    }

    private static string ToSnakeCase(string name) =>
        Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", "_").ToLowerInvariant();
}