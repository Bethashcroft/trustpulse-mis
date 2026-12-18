using TrustPulse.Domain;

namespace TrustPulse.Api.Contracts;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    Guid? SchoolId,
    string? SchoolName);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);

public sealed record DemoAccountDto(
    string Email,
    string FullName,
    string Role,
    string ScopeLabel);

public sealed record SchoolDto(
    Guid Id,
    string Name,
    string Urn,
    string Phase,
    string Town);

public sealed record ClassGroupDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    string Name,
    int YearGroup,
    string Subject,
    Guid TeacherId,
    string TeacherName,
    int StudentCount);

public sealed record StudentDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    Guid ClassGroupId,
    string ClassName,
    string Upn,
    string FirstName,
    string LastName,
    string FullName,
    int YearGroup);

public sealed record RegisterStudentRowDto(
    Guid StudentId,
    string Upn,
    string FullName,
    int YearGroup,
    string? Code,
    string? Note,
    DateTime? UpdatedAtUtc);

public sealed record RegisterResponseDto(
    Guid ClassGroupId,
    string ClassName,
    Guid SchoolId,
    string SchoolName,
    DateOnly Date,
    string Session,
    int MarkedCount,
    int TotalStudents,
    IReadOnlyList<RegisterStudentRowDto> Students);

public sealed record RegisterMarkInput(
    Guid StudentId,
    string Code,
    string? Note);

public sealed record SaveRegisterRequest(
    Guid ClassGroupId,
    DateOnly Date,
    AttendanceSession Session,
    IReadOnlyList<RegisterMarkInput> Marks);

public sealed record SaveRegisterResponse(
    int CreatedCount,
    int UpdatedCount,
    int UnchangedCount,
    DateTime SavedAtUtc);

public sealed record BehaviourIncidentDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    Guid StudentId,
    string StudentName,
    string StudentUpn,
    string ClassName,
    int YearGroup,
    string Category,
    string Severity,
    string Summary,
    string Status,
    string RecordedByName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CreateIncidentRequest(
    Guid StudentId,
    IncidentCategory Category,
    IncidentSeverity Severity,
    string Summary);

public sealed record UpdateIncidentRequest(
    IncidentSeverity? Severity,
    string? Summary,
    IncidentStatus? Status);

public sealed record WeeklyAttendancePointDto(
    DateOnly WeekStart,
    string Label,
    double AttendanceRate,
    int PresentSessions,
    int TotalSessions);

public sealed record SchoolComparisonDto(
    Guid SchoolId,
    string SchoolName,
    string Town,
    int StudentCount,
    double AttendanceRate,
    int PersistentAbsenceCount,
    int OpenIncidentsCount);

public sealed record PersistentAbsenceStudentDto(
    Guid StudentId,
    string StudentName,
    string Upn,
    Guid SchoolId,
    string SchoolName,
    string ClassName,
    int YearGroup,
    int PresentSessions,
    int TotalSessions,
    double AttendanceRate);

public sealed record AnalyticsSummaryDto(
    string ScopeLabel,
    int TotalStudents,
    double OverallAttendanceRate,
    int TotalSessionsRecorded,
    int PersistentAbsenceCount,
    int OpenIncidentsCount,
    int SafeguardingOpenCount,
    IReadOnlyList<WeeklyAttendancePointDto> WeeklyTrend,
    IReadOnlyList<PersistentAbsenceStudentDto> PersistentAbsenceAlerts,
    IReadOnlyList<SchoolComparisonDto> SchoolComparisons);

public sealed record AuditEventDto(
    Guid Id,
    Guid? SchoolId,
    string? SchoolName,
    string ActorEmail,
    string Action,
    string EntityType,
    string EntityId,
    string DetailsJson,
    DateTime OccurredAtUtc);
