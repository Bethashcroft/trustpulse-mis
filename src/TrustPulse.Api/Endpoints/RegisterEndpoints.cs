using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Contracts;
using TrustPulse.Api.Services;
using TrustPulse.Domain;
using TrustPulse.Domain.Entities;
using TrustPulse.Infrastructure.Data;

namespace TrustPulse.Api.Endpoints;

public static class RegisterEndpoints
{
    public static void MapRegisterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/registers").WithTags("Attendance Registers").RequireAuthorization();

        group.MapGet("/", async (
            Guid classGroupId,
            DateOnly date,
            AttendanceSession session,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (!Enum.IsDefined(session))
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Session must be AM or PM.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var currentUser = CurrentUser.FromPrincipal(principal);
            var classGroup = await db.ClassGroups
                .AsNoTracking()
                .Include(c => c.School)
                .FirstOrDefaultAsync(c => c.Id == classGroupId, ct);

            if (classGroup is null)
            {
                return Results.NotFound();
            }

            if (!access.CanAccessClass(currentUser, classGroup))
            {
                return Results.Forbid();
            }

            var students = await db.Students
                .AsNoTracking()
                .Where(s => s.ClassGroupId == classGroupId)
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync(ct);

            var marksByStudent = await db.AttendanceMarks
                .AsNoTracking()
                .Where(m => m.ClassGroupId == classGroupId && m.Date == date && m.Session == session)
                .ToDictionaryAsync(m => m.StudentId, ct);

            var rows = students.Select(s =>
            {
                marksByStudent.TryGetValue(s.Id, out var mark);
                return new RegisterStudentRowDto(
                    s.Id,
                    s.Upn,
                    s.FullName,
                    s.YearGroup,
                    mark?.Code,
                    mark?.Note,
                    mark?.UpdatedAtUtc);
            }).ToList();

            var response = new RegisterResponseDto(
                classGroup.Id,
                classGroup.Name,
                classGroup.SchoolId,
                classGroup.School.Name,
                date,
                session.ToString(),
                rows.Count(r => r.Code is not null),
                rows.Count,
                rows);

            return Results.Ok(response);
        });

        group.MapPut("/", async (
            SaveRegisterRequest request,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AuditService audit,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (!Enum.IsDefined(request.Session))
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Session must be AM or PM.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (request.Marks is null || request.Marks.Count == 0)
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "At least one attendance mark is required.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var currentUser = CurrentUser.FromPrincipal(principal);
            var classGroup = await db.ClassGroups
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.ClassGroupId, ct);

            if (classGroup is null)
            {
                return Results.NotFound();
            }

            if (!access.CanAccessClass(currentUser, classGroup))
            {
                return Results.Forbid();
            }

            var duplicateStudents = request.Marks
                .GroupBy(m => m.StudentId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateStudents.Count > 0)
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Duplicate student entries were supplied in the same register submission.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            foreach (var mark in request.Marks)
            {
                if (string.IsNullOrWhiteSpace(mark.Code) ||
                    !AttendanceCodes.IsValidForSession(mark.Code.Trim(), request.Session))
                {
                    return Results.Problem(
                        title: "Invalid attendance code",
                        detail: $"Code '{mark.Code}' is not a valid UK DfE attendance code for session {request.Session}.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (mark.Note is { Length: > 300 })
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: "Attendance notes must be 300 characters or fewer.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
            }

            var classStudents = await db.Students
                .AsNoTracking()
                .Where(s => s.ClassGroupId == request.ClassGroupId)
                .Select(s => new { s.Id, FullName = s.FirstName + " " + s.LastName })
                .ToDictionaryAsync(s => s.Id, s => s.FullName, ct);

            var invalidStudentIds = request.Marks
                .Select(m => m.StudentId)
                .Where(id => !classStudents.ContainsKey(id))
                .ToList();

            if (invalidStudentIds.Count > 0)
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "One or more students do not belong to the specified class.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var studentIds = request.Marks.Select(m => m.StudentId).ToList();
            var existingMarks = await db.AttendanceMarks
                .Where(m =>
                    studentIds.Contains(m.StudentId) &&
                    m.Date == request.Date &&
                    m.Session == request.Session)
                .ToDictionaryAsync(m => m.StudentId, ct);

            var nowUtc = DateTime.UtcNow;
            var created = 0;
            var updated = 0;
            var unchanged = 0;
            var changes = new List<object>();

            foreach (var input in request.Marks)
            {
                var normalizedCode = input.Code.Trim();
                var normalizedNote = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

                if (existingMarks.TryGetValue(input.StudentId, out var existing))
                {
                    if (existing.Code == normalizedCode && existing.Note == normalizedNote)
                    {
                        unchanged++;
                        continue;
                    }

                    changes.Add(new
                    {
                        studentId = input.StudentId,
                        student = classStudents[input.StudentId],
                        previousCode = existing.Code,
                        newCode = normalizedCode,
                        previousNote = existing.Note,
                        newNote = normalizedNote
                    });

                    existing.Code = normalizedCode;
                    existing.Note = normalizedNote;
                    existing.RecordedByUserId = currentUser.UserId;
                    existing.UpdatedAtUtc = nowUtc;
                    updated++;
                }
                else
                {
                    db.AttendanceMarks.Add(new AttendanceMark
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = classGroup.SchoolId,
                        StudentId = input.StudentId,
                        ClassGroupId = classGroup.Id,
                        Date = request.Date,
                        Session = request.Session,
                        Code = normalizedCode,
                        Note = normalizedNote,
                        RecordedByUserId = currentUser.UserId,
                        UpdatedAtUtc = nowUtc
                    });
                    created++;
                }
            }

            if (created > 0 || updated > 0)
            {
                audit.Record(
                    currentUser,
                    classGroup.SchoolId,
                    updated > 0 ? "AttendanceRegister.Amended" : "AttendanceRegister.Saved",
                    nameof(AttendanceMark),
                    $"{classGroup.Id}:{request.Date:yyyy-MM-dd}:{request.Session}",
                    new
                    {
                        className = classGroup.Name,
                        date = request.Date.ToString("yyyy-MM-dd"),
                        session = request.Session.ToString(),
                        created,
                        updated,
                        unchanged,
                        amendedMarks = changes
                    });
            }

            await db.SaveChangesAsync(ct);

            return Results.Ok(new SaveRegisterResponse(created, updated, unchanged, nowUtc));
        });
    }
}
