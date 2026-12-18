using System.Net;
using System.Net.Http.Json;
using TrustPulse.Api.Contracts;
using TrustPulse.Domain;
using TrustPulse.Infrastructure.Data;
using Xunit;

namespace TrustPulse.Api.Tests;

[Collection(TrustPulseCollection.Name)]
public sealed class RegisterAndIncidentTests(TrustPulseWebFactory factory)
{
    [Fact]
    public async Task Saving_and_amending_register_is_idempotent_and_records_audit_event()
    {
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");
        using var adminClient = await factory.CreateAuthenticatedClientAsync("admin@oakwood.tvat.org.uk");

        var targetDate = new DateOnly(2026, 11, 2);

        var register = await teacherClient.GetFromJsonAsync<RegisterResponseDto>(
            $"/api/registers?classGroupId={SeedData.Oakwood9AMathsId}&date={targetDate:yyyy-MM-dd}&session=AM",
            TrustPulseWebFactory.JsonOptions);

        Assert.NotNull(register);
        Assert.Equal(16, register.TotalStudents);

        var firstStudent = register.Students[0];
        var secondStudent = register.Students[1];

        // 1. Initial save
        var initialSave = await teacherClient.PutAsJsonAsync("/api/registers", new SaveRegisterRequest(
            SeedData.Oakwood9AMathsId,
            targetDate,
            AttendanceSession.AM,
            [
                new RegisterMarkInput(firstStudent.StudentId, "/", null),
                new RegisterMarkInput(secondStudent.StudentId, "L", "Bus delayed")
            ]));
        initialSave.EnsureSuccessStatusCode();
        var initialResult = await initialSave.Content.ReadFromJsonAsync<SaveRegisterResponse>(TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(initialResult);
        Assert.Equal(2, initialResult.CreatedCount);
        Assert.Equal(0, initialResult.UpdatedCount);

        // 2. Amend one mark, leave the other unchanged
        var amendSave = await teacherClient.PutAsJsonAsync("/api/registers", new SaveRegisterRequest(
            SeedData.Oakwood9AMathsId,
            targetDate,
            AttendanceSession.AM,
            [
                new RegisterMarkInput(firstStudent.StudentId, "/", null),
                new RegisterMarkInput(secondStudent.StudentId, "I", "Sent home unwell")
            ]));
        amendSave.EnsureSuccessStatusCode();
        var amendResult = await amendSave.Content.ReadFromJsonAsync<SaveRegisterResponse>(TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(amendResult);
        Assert.Equal(0, amendResult.CreatedCount);
        Assert.Equal(1, amendResult.UpdatedCount);
        Assert.Equal(1, amendResult.UnchangedCount);

        // 3. Verify SchoolAdmin sees the amendment in the audit log
        var auditEvents = await adminClient.GetFromJsonAsync<List<AuditEventDto>>(
            "/api/audit-events?limit=20", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(auditEvents);
        Assert.Contains(auditEvents, e =>
            e.Action == "AttendanceRegister.Amended" &&
            e.ActorEmail == "s.clarke@oakwood.tvat.org.uk" &&
            e.DetailsJson.Contains("previousCode", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Register_rejects_invalid_or_wrong_session_attendance_codes()
    {
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");

        var students = await teacherClient.GetFromJsonAsync<List<StudentDto>>(
            $"/api/students?classGroupId={SeedData.Oakwood9AMathsId}",
            TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(students);
        var studentId = students[0].Id;

        // PM present code "\" is invalid for AM session
        var wrongSession = await teacherClient.PutAsJsonAsync("/api/registers", new SaveRegisterRequest(
            SeedData.Oakwood9AMathsId,
            new DateOnly(2026, 11, 3),
            AttendanceSession.AM,
            [new RegisterMarkInput(studentId, "\\", null)]));
        Assert.Equal(HttpStatusCode.BadRequest, wrongSession.StatusCode);

        // Unknown code "Z" is rejected
        var unknownCode = await teacherClient.PutAsJsonAsync("/api/registers", new SaveRegisterRequest(
            SeedData.Oakwood9AMathsId,
            new DateOnly(2026, 11, 3),
            AttendanceSession.AM,
            [new RegisterMarkInput(studentId, "Z", null)]));
        Assert.Equal(HttpStatusCode.BadRequest, unknownCode.StatusCode);
    }

    [Fact]
    public async Task Behaviour_incident_full_crud_lifecycle_writes_audit_events()
    {
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");
        using var adminClient = await factory.CreateAuthenticatedClientAsync("admin@oakwood.tvat.org.uk");

        var students = await teacherClient.GetFromJsonAsync<List<StudentDto>>(
            $"/api/students?classGroupId={SeedData.Oakwood9AMathsId}",
            TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(students);
        var student = students[0];

        // Create
        var createResp = await teacherClient.PostAsJsonAsync("/api/incidents", new CreateIncidentRequest(
            student.Id,
            IncidentCategory.Homework,
            IncidentSeverity.Medium,
            "Integration test: missing trigonometry homework set."));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<BehaviourIncidentDto>(TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Open", created.Status);

        // Update status
        var patchResp = await adminClient.PatchAsJsonAsync(
            $"/api/incidents/{created.Id}",
            new UpdateIncidentRequest(IncidentSeverity.Low, null, IncidentStatus.Resolved));
        patchResp.EnsureSuccessStatusCode();
        var updated = await patchResp.Content.ReadFromJsonAsync<BehaviourIncidentDto>(TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal("Resolved", updated.Status);
        Assert.Equal("Low", updated.Severity);

        // Delete (allowed for SchoolAdmin)
        var deleteResp = await adminClient.DeleteAsync($"/api/incidents/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        // Verify audit trail recorded Create, Update, and Delete
        var audits = await adminClient.GetFromJsonAsync<List<AuditEventDto>>(
            "/api/audit-events?limit=50", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(audits);
        var incidentAudits = audits.Where(a => a.EntityId == created.Id.ToString()).Select(a => a.Action).ToHashSet();
        Assert.Contains("BehaviourIncident.Created", incidentAudits);
        Assert.Contains("BehaviourIncident.Updated", incidentAudits);
        Assert.Contains("BehaviourIncident.Deleted", incidentAudits);
    }

    [Fact]
    public async Task Full_name_search_matches_students_and_incidents()
    {
        using var adminClient = await factory.CreateAuthenticatedClientAsync("admin@oakwood.tvat.org.uk");

        var incidents = await adminClient.GetFromJsonAsync<List<BehaviourIncidentDto>>(
            "/api/incidents", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(incidents);
        Assert.NotEmpty(incidents);

        var targetName = incidents[0].StudentName;
        Assert.Contains(' ', targetName);

        var matchedStudents = await adminClient.GetFromJsonAsync<List<StudentDto>>(
            $"/api/students?search={Uri.EscapeDataString(targetName)}", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(matchedStudents);
        Assert.Contains(matchedStudents, s => s.FullName == targetName);

        var matchedIncidents = await adminClient.GetFromJsonAsync<List<BehaviourIncidentDto>>(
            $"/api/incidents?search={Uri.EscapeDataString(targetName)}", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(matchedIncidents);
        Assert.Contains(matchedIncidents, i => i.StudentName == targetName);
    }

    [Fact]
    public async Task Endpoints_reject_undefined_integer_enum_values()
    {
        using var teacherClient = await factory.CreateAuthenticatedClientAsync("s.clarke@oakwood.tvat.org.uk");

        var students = await teacherClient.GetFromJsonAsync<List<StudentDto>>(
            $"/api/students?classGroupId={SeedData.Oakwood9AMathsId}",
            TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(students);
        var studentId = students[0].Id;

        using var badIncidentJson = new StringContent(
            $$"""{"studentId":"{{studentId}}","category":999,"severity":1,"summary":"Invalid enum category test"}""",
            System.Text.Encoding.UTF8,
            "application/json");
        var badIncidentResp = await teacherClient.PostAsync("/api/incidents", badIncidentJson);
        Assert.Equal(HttpStatusCode.BadRequest, badIncidentResp.StatusCode);

        using var badRegisterJson = new StringContent(
            $$"""{"classGroupId":"{{SeedData.Oakwood9AMathsId}}","date":"2026-11-04","session":99,"marks":[{"studentId":"{{studentId}}","code":"I","note":null}]}""",
            System.Text.Encoding.UTF8,
            "application/json");
        var badRegisterResp = await teacherClient.PutAsync("/api/registers", badRegisterJson);
        Assert.Equal(HttpStatusCode.BadRequest, badRegisterResp.StatusCode);
    }

    [Fact]
    public async Task No_op_incident_patch_does_not_create_audit_event()
    {
        using var adminClient = await factory.CreateAuthenticatedClientAsync("admin@oakwood.tvat.org.uk");

        var incidents = await adminClient.GetFromJsonAsync<List<BehaviourIncidentDto>>(
            "/api/incidents", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(incidents);
        var target = incidents[0];

        var beforeAudits = await adminClient.GetFromJsonAsync<List<AuditEventDto>>(
            "/api/audit-events?limit=100", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(beforeAudits);
        var beforeCount = beforeAudits.Count(a => a.EntityId == target.Id.ToString() && a.Action == "BehaviourIncident.Updated");

        var sameStatus = Enum.Parse<IncidentStatus>(target.Status);
        var patchResp = await adminClient.PatchAsJsonAsync(
            $"/api/incidents/{target.Id}",
            new UpdateIncidentRequest(null, null, sameStatus));
        patchResp.EnsureSuccessStatusCode();

        var afterAudits = await adminClient.GetFromJsonAsync<List<AuditEventDto>>(
            "/api/audit-events?limit=100", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(afterAudits);
        var afterCount = afterAudits.Count(a => a.EntityId == target.Id.ToString() && a.Action == "BehaviourIncident.Updated");

        Assert.Equal(beforeCount, afterCount);
    }

    [Fact]
    public async Task Analytics_school_comparison_and_alerts_agree_on_persistent_absence_counts()
    {
        using var trustAdmin = await factory.CreateAuthenticatedClientAsync("trust.admin@tvat.org.uk");

        var summary = await trustAdmin.GetFromJsonAsync<AnalyticsSummaryDto>(
            "/api/analytics/summary", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(summary);
        Assert.Equal(
            summary.PersistentAbsenceAlerts.Count,
            summary.SchoolComparisons.Sum(s => s.PersistentAbsenceCount));

        // Ensure no seeded audit event contains a bogus Open -> Open update
        var audits = await trustAdmin.GetFromJsonAsync<List<AuditEventDto>>(
            "/api/audit-events?limit=50", TrustPulseWebFactory.JsonOptions);
        Assert.NotNull(audits);
        Assert.DoesNotContain(audits, a =>
            a.Action == "BehaviourIncident.Updated" &&
            a.DetailsJson.Contains("\"previousStatus\":\"Open\",\"newStatus\":\"Open\"", StringComparison.Ordinal));
    }
}
