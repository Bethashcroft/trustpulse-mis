namespace TrustPulse.Domain.Entities;

public sealed class School
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Urn { get; set; } = string.Empty;
    public string Phase { get; set; } = "Secondary";
    public string Town { get; set; } = string.Empty;

    public ICollection<User> Users { get; set; } = [];
    public ICollection<ClassGroup> ClassGroups { get; set; } = [];
    public ICollection<Student> Students { get; set; } = [];
}

public sealed class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public Guid? SchoolId { get; set; }

    public School? School { get; set; }
    public ICollection<ClassGroup> TaughtClasses { get; set; } = [];
}

public sealed class ClassGroup
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int YearGroup { get; set; }
    public string Subject { get; set; } = string.Empty;
    public Guid TeacherId { get; set; }

    public School School { get; set; } = null!;
    public User Teacher { get; set; } = null!;
    public ICollection<Student> Students { get; set; } = [];
}

public sealed class Student
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid ClassGroupId { get; set; }
    public string Upn { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int YearGroup { get; set; }

    public School School { get; set; } = null!;
    public ClassGroup ClassGroup { get; set; } = null!;
    public ICollection<AttendanceMark> AttendanceMarks { get; set; } = [];
    public ICollection<BehaviourIncident> BehaviourIncidents { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}";
}

public sealed class AttendanceMark
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid StudentId { get; set; }
    public Guid ClassGroupId { get; set; }
    public DateOnly Date { get; set; }
    public AttendanceSession Session { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Note { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public School School { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public ClassGroup ClassGroup { get; set; } = null!;
    public User RecordedByUser { get; set; } = null!;
}

public sealed class BehaviourIncident
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid StudentId { get; set; }
    public IncidentCategory Category { get; set; }
    public IncidentSeverity Severity { get; set; }
    public string Summary { get; set; } = string.Empty;
    public IncidentStatus Status { get; set; } = IncidentStatus.Open;
    public Guid RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public School School { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public User RecordedByUser { get; set; } = null!;
}

public sealed class AuditEvent
{
    public Guid Id { get; set; }
    public Guid? SchoolId { get; set; }
    public Guid ActorUserId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string DetailsJson { get; set; } = "{}";
    public DateTime OccurredAtUtc { get; set; }
}
