using System.Net;
using System.Net.Http.Json;
using TrustPulse.Api.Contracts;
using TrustPulse.Domain;
using TrustPulse.Infrastructure.Data;
using Xunit;

namespace TrustPulse.Api.Tests;

[Collection(TrustPulseCollection.Name)]
public sealed class RbacAndIsolationTests(TrustPulseWebFactory factory)
{
    [Fact]
    public async Task Unauthenticated_requests_return_401()
    {
        using var client = factory.CreateClient();

        var schoolsResp = await client.GetAsync("/api/schools");
        var analyticsResp = await client.GetAsync("/api/analytics/summary");
        var incidentsResp = await client.GetAsync("/api/incidents");

        Assert.Equal(HttpStatusCode.Unauthorized, schoolsResp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, analyticsResp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, incidentsResp.StatusCode);
    }

    [Fact]
    public async Task Teacher_cannot_access_another_schools_data_or_other_teachers_class()
    {
        // Sarah Clarke teaches 9A Maths & 10B Maths at Oakwood Academy
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");

        // 1. Cross-school queries must be rejected with 403 Forbidden
        var bramptonClasses = await teacherClient.GetAsync($"/api/classes?schoolId={SeedData.BramptonId}");
        Assert.Equal(HttpStatusCode.Forbidden, bramptonClasses.StatusCode);

        var bramptonAnalytics = await teacherClient.GetAsync($"/api/analytics/summary?schoolId={SeedData.BramptonId}");
        Assert.Equal(HttpStatusCode.Forbidden, bramptonAnalytics.StatusCode);

        // 2. Another teacher's class in the SAME school (Marcus Reid's 8C English) must return 403
        var otherTeacherRegister = await teacherClient.GetAsync(
            $"/api/registers?classGroupId={SeedData.Oakwood8CEnglishId}&date=2026-12-15&session=AM");
        Assert.Equal(HttpStatusCode.Forbidden, otherTeacherRegister.StatusCode);

        // 3. Audit trail is restricted to SchoolAdmin & TrustAdmin
        var auditResp = await teacherClient.GetAsync("/api/audit-events");
        Assert.Equal(HttpStatusCode.Forbidden, auditResp.StatusCode);

        // 4. Teacher's own classes list contains ONLY her 2 assigned classes
        var myClasses = await teacherClient.GetFromJsonAsync<List<ClassGroupDto>>(
            "/api/classes", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(myClasses);
        Assert.Equal(2, myClasses.Count);
        Assert.All(myClasses, c => Assert.Equal(SeedData.OakwoodTeacher1Id, c.TeacherId));
    }

    [Fact]
    public async Task Teacher_cannot_delete_behaviour_incidents()
    {
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");

        var incidents = await teacherClient.GetFromJsonAsync<List<BehaviourIncidentDto>>(
            "/api/incidents", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(incidents);
        Assert.NotEmpty(incidents);

        var deleteResp = await teacherClient.DeleteAsync($"/api/incidents/{incidents[0].Id}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteResp.StatusCode);
    }

    [Fact]
    public async Task SchoolAdmin_is_strictly_scoped_to_their_own_school()
    {
        using var oakwoodAdmin = await factory.CreateAuthenticatedClientAsync("admin@oakwood.tvat.org.uk");

        // Can access all classes at Oakwood (including Marcus Reid's 8C English)
        var oakwoodClasses = await oakwoodAdmin.GetFromJsonAsync<List<ClassGroupDto>>(
            "/api/classes", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(oakwoodClasses);
        Assert.Equal(3, oakwoodClasses.Count);
        Assert.All(oakwoodClasses, c => Assert.Equal(SeedData.OakwoodId, c.SchoolId));

        // Cannot query Brampton analytics, classes, or audit events
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await oakwoodAdmin.GetAsync($"/api/analytics/summary?schoolId={SeedData.BramptonId}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await oakwoodAdmin.GetAsync($"/api/audit-events?schoolId={SeedData.BramptonId}")).StatusCode);

        // Cannot submit a register for Brampton
        var saveAttempt = await oakwoodAdmin.PutAsJsonAsync("/api/registers", new SaveRegisterRequest(
            SeedData.Brampton9AScienceId,
            new DateOnly(2026, 12, 15),
            AttendanceSession.AM,
            [new RegisterMarkInput(Guid.NewGuid(), "/", null)]));
        Assert.Equal(HttpStatusCode.Forbidden, saveAttempt.StatusCode);
    }

    [Fact]
    public async Task TrustAdmin_sees_all_three_schools_and_trust_comparisons()
    {
        using var trustAdmin = await factory.CreateAuthenticatedClientAsync("trust.admin@tvat.org.uk");

        var schools = await trustAdmin.GetFromJsonAsync<List<SchoolDto>>(
            "/api/schools", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(schools);
        Assert.Equal(3, schools.Count);

        var summary = await trustAdmin.GetFromJsonAsync<AnalyticsSummaryDto>(
            "/api/analytics/summary", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(summary);
        Assert.Equal(3, summary.SchoolComparisons.Count);
        Assert.True(summary.PersistentAbsenceAlerts.Count >= 6);
        Assert.All(summary.PersistentAbsenceAlerts, p => Assert.True(p.AttendanceRate < 90.0));
    }
}
