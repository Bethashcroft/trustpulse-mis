using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Contracts;
using TrustPulse.Api.Services;
using TrustPulse.Domain;
using TrustPulse.Domain.Entities;
using TrustPulse.Infrastructure.Data;

namespace TrustPulse.Api.Endpoints;

public static class IncidentEndpoints
{
    public static void MapIncidentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/incidents").WithTags("Behaviour Incidents").RequireAuthorization();

        group.MapGet("/", async (
            Guid? schoolId,
            IncidentCategory? category,
            IncidentStatus? status,
            string? search,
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

            var query = db.BehaviourIncidents.AsNoTracking();

            if (effectiveSchoolId.HasValue)
            {
                query = query.Where(b => b.SchoolId == effectiveSchoolId.Value);
            }

            if (currentUser.IsTeacher)
            {
                query = query.Where(b => b.Student.ClassGroup.TeacherId == currentUser.UserId);
            }

            if (category.HasValue)
            {
                query = query.Where(b => b.Category == category.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(b => b.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(b =>
                    (b.Student.FirstName + " " + b.Student.LastName).ToLower().Contains(term) ||
                    b.Student.Upn.ToLower().Contains(term) ||
                    b.Summary.ToLower().Contains(term));
            }

            var incidents = await query
                .OrderByDescending(b => b.CreatedAtUtc)
                .Select(b => new BehaviourIncidentDto(
                    b.Id,
                    b.SchoolId,
                    b.School.Name,
                    b.StudentId,
                    b.Student.FirstName + " " + b.Student.LastName,
                    b.Student.Upn,
                    b.Student.ClassGroup.Name,
                    b.Student.YearGroup,
                    b.Category.ToString(),
                    b.Severity.ToString(),
                    b.Summary,
                    b.Status.ToString(),
                    b.RecordedByUser.FullName,
                    b.CreatedAtUtc,
                    b.UpdatedAtUtc))
                .ToListAsync(ct);

            return Results.Ok(incidents);
        });

        group.MapPost("/", async (
            CreateIncidentRequest request,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AuditService audit,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (!Enum.IsDefined(request.Category))
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Invalid behaviour incident category.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (!Enum.IsDefined(request.Severity))
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Invalid behaviour incident severity.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (string.IsNullOrWhiteSpace(request.Summary) || request.Summary.Trim().Length < 5)
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Summary must be at least 5 characters.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (request.Summary.Trim().Length > 600)
            {
                return Results.Problem(
                    title: "Validation failed",
                    detail: "Summary must be 600 characters or fewer.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var currentUser = CurrentUser.FromPrincipal(principal);
            var student = await db.Students
                .AsNoTracking()
                .Include(s => s.School)
                .Include(s => s.ClassGroup)
                .FirstOrDefaultAsync(s => s.Id == request.StudentId, ct);

            if (student is null)
            {
                return Results.NotFound();
            }

            if (!access.CanAccessStudent(currentUser, student, student.ClassGroup.TeacherId))
            {
                return Results.Forbid();
            }

            var nowUtc = DateTime.UtcNow;
            var incident = new BehaviourIncident
            {
                Id = Guid.NewGuid(),
                SchoolId = student.SchoolId,
                StudentId = student.Id,
                Category = request.Category,
                Severity = request.Severity,
                Summary = request.Summary.Trim(),
                Status = request.Category == IncidentCategory.Positive ? IncidentStatus.Resolved : IncidentStatus.Open,
                RecordedByUserId = currentUser.UserId,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc
            };

            db.BehaviourIncidents.Add(incident);

            audit.Record(
                currentUser,
                incident.SchoolId,
                "BehaviourIncident.Created",
                nameof(BehaviourIncident),
                incident.Id.ToString(),
                new
                {
                    student = student.FullName,
                    category = incident.Category.ToString(),
                    severity = incident.Severity.ToString(),
                    status = incident.Status.ToString()
                });

            await db.SaveChangesAsync(ct);

            var dto = new BehaviourIncidentDto(
                incident.Id,
                incident.SchoolId,
                student.School.Name,
                student.Id,
                student.FullName,
                student.Upn,
                student.ClassGroup.Name,
                student.YearGroup,
                incident.Category.ToString(),
                incident.Severity.ToString(),
                incident.Summary,
                incident.Status.ToString(),
                currentUser.FullName,
                incident.CreatedAtUtc,
                incident.UpdatedAtUtc);

            return Results.Created($"/api/incidents/{incident.Id}", dto);
        });

        group.MapPatch("/{id:guid}", async (
            Guid id,
            UpdateIncidentRequest request,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AuditService audit,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            var incident = await db.BehaviourIncidents
                .Include(b => b.School)
                .Include(b => b.Student)
                    .ThenInclude(s => s.ClassGroup)
                .Include(b => b.RecordedByUser)
                .FirstOrDefaultAsync(b => b.Id == id, ct);

            if (incident is null)
            {
                return Results.NotFound();
            }

            if (!access.CanAccessStudent(currentUser, incident.Student, incident.Student.ClassGroup.TeacherId))
            {
                return Results.Forbid();
            }

            var previousStatus = incident.Status;
            var previousSeverity = incident.Severity;
            var previousSummary = incident.Summary;

            if (request.Summary is not null)
            {
                var trimmed = request.Summary.Trim();
                if (trimmed.Length is < 5 or > 600)
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: "Summary must be between 5 and 600 characters.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                incident.Summary = trimmed;
            }

            if (request.Severity.HasValue)
            {
                if (!Enum.IsDefined(request.Severity.Value))
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: "Invalid behaviour incident severity.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                incident.Severity = request.Severity.Value;
            }

            if (request.Status.HasValue)
            {
                if (!Enum.IsDefined(request.Status.Value))
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: "Invalid behaviour incident status.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                incident.Status = request.Status.Value;
            }

            var hasChanges = incident.Status != previousStatus
                || incident.Severity != previousSeverity
                || !string.Equals(incident.Summary, previousSummary, StringComparison.Ordinal);

            if (hasChanges)
            {
                incident.UpdatedAtUtc = DateTime.UtcNow;

                audit.Record(
                    currentUser,
                    incident.SchoolId,
                    "BehaviourIncident.Updated",
                    nameof(BehaviourIncident),
                    incident.Id.ToString(),
                    new
                    {
                        student = incident.Student.FullName,
                        previousStatus = previousStatus.ToString(),
                        newStatus = incident.Status.ToString(),
                        previousSeverity = previousSeverity.ToString(),
                        newSeverity = incident.Severity.ToString(),
                        summaryChanged = !string.Equals(incident.Summary, previousSummary, StringComparison.Ordinal)
                    });

                await db.SaveChangesAsync(ct);
            }

            var dto = new BehaviourIncidentDto(
                incident.Id,
                incident.SchoolId,
                incident.School.Name,
                incident.StudentId,
                incident.Student.FullName,
                incident.Student.Upn,
                incident.Student.ClassGroup.Name,
                incident.Student.YearGroup,
                incident.Category.ToString(),
                incident.Severity.ToString(),
                incident.Summary,
                incident.Status.ToString(),
                incident.RecordedByUser.FullName,
                incident.CreatedAtUtc,
                incident.UpdatedAtUtc);

            return Results.Ok(dto);
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            TenantAccessService access,
            AuditService audit,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            var incident = await db.BehaviourIncidents
                .Include(b => b.Student)
                .FirstOrDefaultAsync(b => b.Id == id, ct);

            if (incident is null)
            {
                return Results.NotFound();
            }

            if (!access.CanDeleteIncident(currentUser, incident.SchoolId))
            {
                return Results.Forbid();
            }

            audit.Record(
                currentUser,
                incident.SchoolId,
                "BehaviourIncident.Deleted",
                nameof(BehaviourIncident),
                incident.Id.ToString(),
                new
                {
                    student = incident.Student.FullName,
                    category = incident.Category.ToString(),
                    summary = incident.Summary
                });

            db.BehaviourIncidents.Remove(incident);
            await db.SaveChangesAsync(ct);

            return Results.NoContent();
        });
    }
}
