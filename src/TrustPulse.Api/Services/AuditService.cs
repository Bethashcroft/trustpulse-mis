using System.Text.Json;
using TrustPulse.Api.Auth;
using TrustPulse.Domain.Entities;
using TrustPulse.Infrastructure.Data;

namespace TrustPulse.Api.Services;

public sealed class AuditService(AppDbContext db)
{
    public void Record(
        CurrentUser actor,
        Guid? schoolId,
        string action,
        string entityType,
        string entityId,
        object details)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            SchoolId = schoolId,
            ActorUserId = actor.UserId,
            ActorEmail = actor.Email,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            DetailsJson = JsonSerializer.Serialize(details),
            OccurredAtUtc = DateTime.UtcNow
        });
    }
}
