using TrustPulse.Api.Auth;
using TrustPulse.Domain;
using TrustPulse.Domain.Entities;
using TrustPulse.Infrastructure.Data;
using TrustPulse.Infrastructure.Security;
using Xunit;

namespace TrustPulse.Api.Tests;

public sealed class DomainAndAccessUnitTests
{
    [Theory]
    [InlineData("/", AttendanceSession.AM, true)]
    [InlineData("/", AttendanceSession.PM, false)]
    [InlineData("\\", AttendanceSession.PM, true)]
    [InlineData("\\", AttendanceSession.AM, false)]
    [InlineData("L", AttendanceSession.AM, true)]
    [InlineData("L", AttendanceSession.PM, true)]
    [InlineData("I", AttendanceSession.AM, true)]
    [InlineData("O", AttendanceSession.PM, true)]
    [InlineData("Z", AttendanceSession.AM, false)]
    public void AttendanceCodes_validates_session_rules(string code, AttendanceSession session, bool expected)
    {
        Assert.Equal(expected, AttendanceCodes.IsValidForSession(code, session));
    }

    [Theory]
    [InlineData("/", true)]
    [InlineData("\\", true)]
    [InlineData("L", true)]
    [InlineData("I", false)]
    [InlineData("M", false)]
    [InlineData("U", false)]
    [InlineData("O", false)]
    [InlineData("N", false)]
    public void AttendanceCodes_classifies_present_vs_absent_per_DfE_rules(string code, bool expectedPresent)
    {
        Assert.Equal(expectedPresent, AttendanceCodes.CountsAsPresent(code));
    }

    [Fact]
    public void PasswordHasher_verifies_valid_password_and_rejects_wrong_password()
    {
        var hash = PasswordHasher.Hash("SecureSchoolPass2026!");
        Assert.True(PasswordHasher.Verify("SecureSchoolPass2026!", hash));
        Assert.False(PasswordHasher.Verify("WrongPassword!", hash));
        Assert.False(PasswordHasher.Verify("SecureSchoolPass2026!", "corrupted.hash"));
    }

    [Fact]
    public void TenantAccessService_enforces_school_and_class_boundaries()
    {
        var access = new TenantAccessService();

        var trustAdmin = new CurrentUser(SeedData.TrustAdminId, "trust@tvat.org.uk", "Trust Admin", UserRole.TrustAdmin, null);
        var oakwoodAdmin = new CurrentUser(SeedData.OakwoodAdminId, "admin@oakwood.tvat.org.uk", "Oakwood Admin", UserRole.SchoolAdmin, SeedData.OakwoodId);
        var oakwoodTeacher = new CurrentUser(SeedData.OakwoodTeacher1Id, "t1@oakwood.tvat.org.uk", "Teacher 1", UserRole.Teacher, SeedData.OakwoodId);

        var oakwoodClassOwned = new ClassGroup { Id = SeedData.Oakwood9AMathsId, SchoolId = SeedData.OakwoodId, TeacherId = SeedData.OakwoodTeacher1Id };
        var oakwoodClassOther = new ClassGroup { Id = SeedData.Oakwood8CEnglishId, SchoolId = SeedData.OakwoodId, TeacherId = SeedData.OakwoodTeacher2Id };
        var bramptonClass = new ClassGroup { Id = SeedData.Brampton9AScienceId, SchoolId = SeedData.BramptonId, TeacherId = SeedData.BramptonTeacherId };

        Assert.True(access.CanAccessClass(trustAdmin, bramptonClass));
        Assert.True(access.CanAccessClass(oakwoodAdmin, oakwoodClassOther));
        Assert.False(access.CanAccessClass(oakwoodAdmin, bramptonClass));

        Assert.True(access.CanAccessClass(oakwoodTeacher, oakwoodClassOwned));
        Assert.False(access.CanAccessClass(oakwoodTeacher, oakwoodClassOther));
        Assert.False(access.CanAccessClass(oakwoodTeacher, bramptonClass));

        Assert.Equal((false, (Guid?)null), access.ResolveSchoolScope(oakwoodAdmin, SeedData.BramptonId));
        Assert.Equal((true, (Guid?)SeedData.OakwoodId), access.ResolveSchoolScope(oakwoodAdmin, null));
        Assert.Equal((true, (Guid?)SeedData.BramptonId), access.ResolveSchoolScope(trustAdmin, SeedData.BramptonId));
    }
}
