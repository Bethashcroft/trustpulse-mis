using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Contracts;
using TrustPulse.Domain;
using TrustPulse.Infrastructure.Data;

namespace TrustPulse.Api.Endpoints;

public static class DirectoryEndpoints
{
    public static void MapDirectoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Directory").RequireAuthorization();

        group.MapGet("/attendance-codes", () => Results.Ok(AttendanceCodes.All));

        group.MapGet("/schools", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            var query = db.Schools.AsNoTracking();

            if (!currentUser.IsTrustAdmin)
            {
                query = query.Where(s => s.Id == currentUser.SchoolId);
            }

            var schools = await query
                .OrderBy(s => s.Name)
                .Select(s => new SchoolDto(s.Id, s.Name, s.Urn, s.Phase, s.Town))
                .ToListAsync(ct);

            return Results.Ok(schools);
        });

        group.MapGet("/classes", async (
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

            var query = db.ClassGroups.AsNoTracking();

            if (effectiveSchoolId.HasValue)
            {
                query = query.Where(c => c.SchoolId == effectiveSchoolId.Value);
            }

            if (currentUser.IsTeacher)
            {
                query = query.Where(c => c.TeacherId == currentUser.UserId);
            }

            var classes = await query
                .OrderBy(c => c.School.Name)
                .ThenBy(c => c.YearGroup)
                .ThenBy(c => c.Name)
                .Select(c => new ClassGroupDto(
                    c.Id,
                    c.SchoolId,
                    c.School.Name,
                    c.Name,
                    c.YearGroup,
                    c.Subject,
                    c.TeacherId,
                    c.Teacher.FullName,
                    c.Students.Count))
                .ToListAsync(ct);

            return Results.Ok(classes);
        });

        group.MapGet("/students", async (
            Guid? schoolId,
            Guid? classGroupId,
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

            if (classGroupId.HasValue)
            {
                var targetClass = await db.ClassGroups
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == classGroupId.Value, ct);

                if (targetClass is null)
                {
                    return Results.NotFound();
                }

                if (!access.CanAccessClass(currentUser, targetClass))
                {
                    return Results.Forbid();
                }
            }

            var query = db.Students.AsNoTracking();

            if (effectiveSchoolId.HasValue)
            {
                query = query.Where(s => s.SchoolId == effectiveSchoolId.Value);
            }

            if (currentUser.IsTeacher)
            {
                query = query.Where(s => s.ClassGroup.TeacherId == currentUser.UserId);
            }

            if (classGroupId.HasValue)
            {
                query = query.Where(s => s.ClassGroupId == classGroupId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(s =>
                    (s.FirstName + " " + s.LastName).ToLower().Contains(term) ||
                    s.Upn.ToLower().Contains(term));
            }

            var students = await query
                .OrderBy(s => s.School.Name)
                .ThenBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .Select(s => new StudentDto(
                    s.Id,
                    s.SchoolId,
                    s.School.Name,
                    s.ClassGroupId,
                    s.ClassGroup.Name,
                    s.Upn,
                    s.FirstName,
                    s.LastName,
                    s.FirstName + " " + s.LastName,
                    s.YearGroup))
                .ToListAsync(ct);

            return Results.Ok(students);
        });
    }
}
