using Microsoft.EntityFrameworkCore;
using TrustPulse.Domain.Entities;

namespace TrustPulse.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<School> Schools => Set<School>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ClassGroup> ClassGroups => Set<ClassGroup>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<AttendanceMark> AttendanceMarks => Set<AttendanceMark>();
    public DbSet<BehaviourIncident> BehaviourIncidents => Set<BehaviourIncident>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<School>(entity =>
        {
            entity.ToTable("schools");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).HasMaxLength(160).IsRequired();
            entity.Property(s => s.Urn).HasMaxLength(16).IsRequired();
            entity.Property(s => s.Phase).HasMaxLength(40).IsRequired();
            entity.Property(s => s.Town).HasMaxLength(80).IsRequired();
            entity.HasIndex(s => s.Urn).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).HasMaxLength(200).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(160).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();

            entity.HasOne(u => u.School)
                .WithMany(s => s.Users)
                .HasForeignKey(u => u.SchoolId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClassGroup>(entity =>
        {
            entity.ToTable("class_groups");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(80).IsRequired();
            entity.Property(c => c.Subject).HasMaxLength(80).IsRequired();
            entity.HasIndex(c => new { c.SchoolId, c.Name }).IsUnique();
            entity.HasIndex(c => c.TeacherId);

            entity.HasOne(c => c.School)
                .WithMany(s => s.ClassGroups)
                .HasForeignKey(c => c.SchoolId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Teacher)
                .WithMany(u => u.TaughtClasses)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("students");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Upn).HasMaxLength(20).IsRequired();
            entity.Property(s => s.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(s => s.LastName).HasMaxLength(80).IsRequired();
            entity.HasIndex(s => s.Upn).IsUnique();
            entity.HasIndex(s => new { s.SchoolId, s.ClassGroupId });

            entity.HasOne(s => s.School)
                .WithMany(sc => sc.Students)
                .HasForeignKey(s => s.SchoolId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.ClassGroup)
                .WithMany(c => c.Students)
                .HasForeignKey(s => s.ClassGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AttendanceMark>(entity =>
        {
            entity.ToTable("attendance_marks");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Session).HasConversion<string>().HasMaxLength(8).IsRequired();
            entity.Property(a => a.Code).HasMaxLength(4).IsRequired();
            entity.Property(a => a.Note).HasMaxLength(300);

            // Enforce one mark per student per date per AM/PM session at the database level
            entity.HasIndex(a => new { a.StudentId, a.Date, a.Session }).IsUnique();
            entity.HasIndex(a => new { a.SchoolId, a.Date });
            entity.HasIndex(a => new { a.ClassGroupId, a.Date, a.Session });

            entity.HasOne(a => a.School)
                .WithMany()
                .HasForeignKey(a => a.SchoolId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Student)
                .WithMany(s => s.AttendanceMarks)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.ClassGroup)
                .WithMany()
                .HasForeignKey(a => a.ClassGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.RecordedByUser)
                .WithMany()
                .HasForeignKey(a => a.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BehaviourIncident>(entity =>
        {
            entity.ToTable("behaviour_incidents");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(b => b.Severity).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(b => b.Summary).HasMaxLength(600).IsRequired();

            entity.HasIndex(b => new { b.SchoolId, b.Status, b.CreatedAtUtc });
            entity.HasIndex(b => new { b.StudentId, b.CreatedAtUtc });

            entity.HasOne(b => b.School)
                .WithMany()
                .HasForeignKey(b => b.SchoolId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Student)
                .WithMany(s => s.BehaviourIncidents)
                .HasForeignKey(b => b.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.RecordedByUser)
                .WithMany()
                .HasForeignKey(b => b.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ActorEmail).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Action).HasMaxLength(64).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(64).IsRequired();
            entity.Property(e => e.EntityId).HasMaxLength(64).IsRequired();
            entity.Property(e => e.DetailsJson).HasColumnType("text").IsRequired();

            entity.HasIndex(e => new { e.SchoolId, e.OccurredAtUtc });
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
        });
    }
}
