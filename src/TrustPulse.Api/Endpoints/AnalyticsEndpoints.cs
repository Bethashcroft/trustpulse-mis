using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Contracts;
using TrustPulse.Domain;
using TrustPulse.Infrastructure.Data;

namespace TrustPulse.Api.Endpoints;

public static class AnalyticsEndpoints
{
    private static readonly string[] PresentCodes = ["/", "\\", "L"];

    public static void MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var analyticsGroup = app.MapGroup("/api/analytics").WithTags("Analytics").RequireAuthorization();

        analyticsGroup.MapGet("/summary", async (
            Guid? schoolId,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            var (allowed, effectiveSchoolId) = access.ResolveSchoolScope(currentUser, schoolId);
            if (!allowed)
            {
                return Results.Forbid();
            }

            var studentsQuery = db.Students.AsNoTracking();
            var marksQuery = db.AttendanceMarks.AsNoTracking();
            var incidentsQuery = db.BehaviourIncidents.AsNoTracking();

            if (effectiveSchoolId.HasValue)
            {
                studentsQuery = studentsQuery.Where(s => s.SchoolId == effectiveSchoolId.Value);
                marksQuery = marksQuery.Where(m => m.SchoolId == effectiveSchoolId.Value);
                incidentsQuery = incidentsQuery.Where(b => b.SchoolId == effectiveSchoolId.Value);
            }

            if (currentUser.IsTeacher)
            {
                studentsQuery = studentsQuery.Where(s => s.ClassGroup.TeacherId == currentUser.UserId);
                marksQuery = marksQuery.Where(m => m.ClassGroup.TeacherId == currentUser.UserId);
                incidentsQuery = incidentsQuery.Where(b => b.Student.ClassGroup.TeacherId == currentUser.UserId);
            }

            var totalStudents = await studentsQuery.CountAsync(ct);

            // SQL-aggregated per-student attendance counts (avoids loading raw marks into memory)
            var studentRollups = await marksQuery
                .GroupBy(m => new
                {
                    m.StudentId,
                    m.Student.FirstName,
                    m.Student.LastName,
                    m.Student.Upn,
                    m.SchoolId,
                    SchoolName = m.School.Name,
                    ClassName = m.ClassGroup.Name,
                    m.Student.YearGroup
                })
                .Select(g => new
                {
                    g.Key.StudentId,
                    StudentName = g.Key.FirstName + " " + g.Key.LastName,
                    g.Key.Upn,
                    g.Key.SchoolId,
                    g.Key.SchoolName,
                    g.Key.ClassName,
                    g.Key.YearGroup,
                    TotalSessions = g.Count(),
                    PresentSessions = g.Count(x => PresentCodes.Contains(x.Code))
                })
                .ToListAsync(ct);

            var totalSessions = studentRollups.Sum(r => r.TotalSessions);
            var totalPresent = studentRollups.Sum(r => r.PresentSessions);
            var overallRate = totalSessions == 0
                ? 100.0
                : Math.Round((double)totalPresent / totalSessions * 100.0, 1);

            var persistentAbsenceAlerts = studentRollups
                .Where(r => IsPersistentAbsence(r.PresentSessions, r.TotalSessions))
                .Select(r => new PersistentAbsenceStudentDto(
                    r.StudentId,
                    r.StudentName,
                    r.Upn,
                    r.SchoolId,
                    r.SchoolName,
                    r.ClassName,
                    r.YearGroup,
                    r.PresentSessions,
                    r.TotalSessions,
                    Math.Round((double)r.PresentSessions / r.TotalSessions * 100.0, 1)))
                .OrderBy(s => (double)s.PresentSessions / s.TotalSessions)
                .ThenBy(s => s.StudentName)
                .ToList();

            // SQL-aggregated daily counts -> grouped into Monday-based weeks
            var dailyRollups = await marksQuery
                .GroupBy(m => m.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalSessions = g.Count(),
                    PresentSessions = g.Count(x => PresentCodes.Contains(x.Code))
                })
                .OrderBy(x => x.Date)
                .ToListAsync(ct);

            var weeklyTrend = dailyRollups
                .GroupBy(d => GetMondayOfWeek(d.Date))
                .OrderBy(g => g.Key)
                .TakeLast(6)
                .Select(g =>
                {
                    var weekTotal = g.Sum(x => x.TotalSessions);
                    var weekPresent = g.Sum(x => x.PresentSessions);
                    var rate = weekTotal == 0 ? 100.0 : Math.Round((double)weekPresent / weekTotal * 100.0, 1);
                    return new WeeklyAttendancePointDto(
                        g.Key,
                        g.Key.ToString("dd MMM", CultureInfo.InvariantCulture),
                        rate,
                        weekPresent,
                        weekTotal);
                })
                .ToList();

            var openIncidentsCount = await incidentsQuery
                .CountAsync(b => b.Status != IncidentStatus.Resolved, ct);

            var safeguardingOpenCount = await incidentsQuery
                .CountAsync(b => b.Category == IncidentCategory.Safeguarding && b.Status != IncidentStatus.Resolved, ct);

            var schoolComparisons = new List<SchoolComparisonDto>();
            if (currentUser.IsTrustAdmin)
            {
                var schools = await db.Schools
                    .AsNoTracking()
                    .OrderBy(s => s.Name)
                    .Select(s => new { s.Id, s.Name, s.Town, StudentCount = s.Students.Count })
                    .ToListAsync(ct);

                var openBySchool = await db.BehaviourIncidents
                    .AsNoTracking()
                    .Where(b => b.Status != IncidentStatus.Resolved)
                    .GroupBy(b => b.SchoolId)
                    .Select(g => new { SchoolId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.SchoolId, x => x.Count, ct);

                // For trust comparison, always show all schools if no single-school filter is applied
                var comparisonRollups = effectiveSchoolId.HasValue
                    ? await db.AttendanceMarks.AsNoTracking()
                        .GroupBy(m => new { m.StudentId, m.SchoolId })
                        .Select(g => new
                        {
                            g.Key.StudentId,
                            g.Key.SchoolId,
                            TotalSessions = g.Count(),
                            PresentSessions = g.Count(x => PresentCodes.Contains(x.Code))
                        })
                        .ToListAsync(ct)
                    : studentRollups.Select(r => new
                    {
                        r.StudentId,
                        r.SchoolId,
                        r.TotalSessions,
                        r.PresentSessions
                    }).ToList();

                foreach (var school in schools)
                {
                    var schoolStudents = comparisonRollups.Where(r => r.SchoolId == school.Id).ToList();
                    var sTotal = schoolStudents.Sum(r => r.TotalSessions);
                    var sPresent = schoolStudents.Sum(r => r.PresentSessions);
                    var sRate = sTotal == 0 ? 100.0 : Math.Round((double)sPresent / sTotal * 100.0, 1);
                    var sPersistent = schoolStudents.Count(r =>
                        IsPersistentAbsence(r.PresentSessions, r.TotalSessions));

                    schoolComparisons.Add(new SchoolComparisonDto(
                        school.Id,
                        school.Name,
                        school.Town,
                        school.StudentCount,
                        sRate,
                        sPersistent,
                        openBySchool.GetValueOrDefault(school.Id, 0)));
                }
            }

            string scopeLabel;
            if (currentUser.IsTeacher)
            {
                scopeLabel = "My Assigned Classes";
            }
            else if (effectiveSchoolId.HasValue)
            {
                var schoolName = await db.Schools
                    .AsNoTracking()
                    .Where(s => s.Id == effectiveSchoolId.Value)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync(ct);
                scopeLabel = schoolName ?? "School";
            }
            else
            {
                scopeLabel = "Thames Valley Academies Trust (All Schools)";
            }

            return Results.Ok(new AnalyticsSummaryDto(
                scopeLabel,
                totalStudents,
                overallRate,
                totalSessions,
                persistentAbsenceAlerts.Count,
                openIncidentsCount,
                safeguardingOpenCount,
                weeklyTrend,
                persistentAbsenceAlerts,
                schoolComparisons));
        });

        app.MapGet("/api/audit-events", async (
            Guid? schoolId,
            int? limit,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            if (!access.CanViewAuditLog(currentUser))
            {
                return Results.Forbid();
            }

            var (allowed, effectiveSchoolId) = access.ResolveSchoolScope(currentUser, schoolId);
            if (!allowed)
            {
                return Results.Forbid();
            }

            var take = Math.Clamp(limit ?? 25, 1, 100);
            var query = db.AuditEvents.AsNoTracking();

            if (effectiveSchoolId.HasValue)
            {
                query = query.Where(e => e.SchoolId == effectiveSchoolId.Value);
            }

            var schoolsById = await db.Schools
                .AsNoTracking()
                .ToDictionaryAsync(s => s.Id, s => s.Name, ct);

            var events = await query
                .OrderByDescending(e => e.OccurredAtUtc)
                .Take(take)
                .ToListAsync(ct);

            var dtos = events.Select(e => new AuditEventDto(
                e.Id,
                e.SchoolId,
                e.SchoolId.HasValue ? schoolsById.GetValueOrDefault(e.SchoolId.Value) : null,
                e.ActorEmail,
                e.Action,
                e.EntityType,
                e.EntityId,
                e.DetailsJson,
                e.OccurredAtUtc)).ToList();

            return Results.Ok(dtos);
        })
        .WithTags("Audit")
        .RequireAuthorization();
    }

    private static bool IsPersistentAbsence(int presentSessions, int totalSessions) =>
        totalSessions > 0 && presentSessions * 10 < totalSessions * 9;

    private static DateOnly GetMondayOfWeek(DateOnly date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-diff);
    }
}
