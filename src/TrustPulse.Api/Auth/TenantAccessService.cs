using System.Security.Claims;
using TrustPulse.Domain;
using TrustPulse.Domain.Entities;

namespace TrustPulse.Api.Auth;

public sealed record CurrentUser(
    Guid UserId,
    string Email,
    string FullName,
    UserRole Role,
    Guid? SchoolId)
{
    public bool IsTrustAdmin => Role == UserRole.TrustAdmin;
    public bool IsSchoolAdmin => Role == UserRole.SchoolAdmin;
    public bool IsTeacher => Role == UserRole.Teacher;

    public static CurrentUser FromPrincipal(ClaimsPrincipal principal)
    {
        var userIdRaw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Missing user identifier claim.");
        var email = principal.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("Missing email claim.");
        var fullName = principal.FindFirstValue(ClaimTypes.Name) ?? email;
        var roleRaw = principal.FindFirstValue(ClaimTypes.Role)
            ?? throw new InvalidOperationException("Missing role claim.");
        var schoolIdRaw = principal.FindFirstValue(TrustPulseClaims.SchoolId);

        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new InvalidOperationException("Invalid user identifier claim.");
        }

        if (!Enum.TryParse<UserRole>(roleRaw, out var role))
        {
            throw new InvalidOperationException("Invalid role claim.");
        }

        Guid? schoolId = Guid.TryParse(schoolIdRaw, out var parsedSchoolId) ? parsedSchoolId : null;

        return new CurrentUser(userId, email, fullName, role, schoolId);
    }
}

public sealed class TenantAccessService
{
    /// <summary>
    /// Resolves whether the current user is permitted to query the requested school scope.
    /// Non-TrustAdmin users are strictly restricted to their own SchoolId and receive Forbidden
    /// if they attempt to specify another school.
    /// </summary>
    public (bool Allowed, Guid? EffectiveSchoolId) ResolveSchoolScope(CurrentUser user, Guid? requestedSchoolId)
    {
        if (user.IsTrustAdmin)
        {
            return (true, requestedSchoolId);
        }

        if (!user.SchoolId.HasValue)
        {
            return (false, null);
        }

        if (requestedSchoolId.HasValue && requestedSchoolId.Value != user.SchoolId.Value)
        {
            return (false, null);
        }

        return (true, user.SchoolId.Value);
    }

    public bool CanAccessClass(CurrentUser user, ClassGroup classGroup) => user.Role switch
    {
        UserRole.TrustAdmin => true,
        UserRole.SchoolAdmin => user.SchoolId == classGroup.SchoolId,
        UserRole.Teacher => user.SchoolId == classGroup.SchoolId && classGroup.TeacherId == user.UserId,
        _ => false
    };

    public bool CanAccessStudent(CurrentUser user, Student student, Guid classTeacherId) => user.Role switch
    {
        UserRole.TrustAdmin => true,
        UserRole.SchoolAdmin => user.SchoolId == student.SchoolId,
        UserRole.Teacher => user.SchoolId == student.SchoolId && classTeacherId == user.UserId,
        _ => false
    };

    public bool CanDeleteIncident(CurrentUser user, Guid incidentSchoolId) => user.Role switch
    {
        UserRole.TrustAdmin => true,
        UserRole.SchoolAdmin => user.SchoolId == incidentSchoolId,
        _ => false
    };

    public bool CanViewAuditLog(CurrentUser user) =>
        user.Role is UserRole.TrustAdmin or UserRole.SchoolAdmin;
}
