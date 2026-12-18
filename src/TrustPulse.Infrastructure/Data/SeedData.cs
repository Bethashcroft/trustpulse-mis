using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Domain;
using TrustPulse.Domain.Entities;
using TrustPulse.Infrastructure.Security;

namespace TrustPulse.Infrastructure.Data;

public static class SeedData
{
    public const string DemoPassword = "TrustPulse2026!";

    // Stable deterministic IDs so integration tests and documentation can reference known fixtures
    public static readonly Guid OakwoodId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid BramptonId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid RiversideId = Guid.Parse("11111111-1111-1111-1111-111111111103");

    public static readonly Guid TrustAdminId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    public static readonly Guid OakwoodAdminId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    public static readonly Guid OakwoodTeacher1Id = Guid.Parse("22222222-2222-2222-2222-222222222203");
    public static readonly Guid OakwoodTeacher2Id = Guid.Parse("22222222-2222-2222-2222-222222222204");
    public static readonly Guid BramptonAdminId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    public static readonly Guid BramptonTeacherId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    public static readonly Guid RiversideTeacherId = Guid.Parse("22222222-2222-2222-2222-222222222207");

    public static readonly Guid Oakwood9AMathsId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    public static readonly Guid Oakwood10BMathsId = Guid.Parse("33333333-3333-3333-3333-333333333302");
    public static readonly Guid Oakwood8CEnglishId = Guid.Parse("33333333-3333-3333-3333-333333333303");
    public static readonly Guid Brampton9AScienceId = Guid.Parse("33333333-3333-3333-3333-333333333304");
    public static readonly Guid Brampton11BHistoryId = Guid.Parse("33333333-3333-3333-3333-333333333305");
    public static readonly Guid Riverside7ATutorId = Guid.Parse("33333333-3333-3333-3333-333333333306");
    public static readonly Guid Riverside10AComputingId = Guid.Parse("33333333-3333-3333-3333-333333333307");

    private static readonly string[] FirstNames =
    [
        "Oliver", "Amelia", "George", "Isla", "Arthur", "Ava", "Noah", "Freya",
        "Leo", "Mia", "Oscar", "Willow", "Muhammad", "Sienna", "Harry", "Grace",
        "Theo", "Lily", "Jack", "Poppy", "Alfie", "Evie", "Charlie", "Sophia",
        "Freddie", "Daisy", "Archie", "Florence", "Henry", "Rosie", "Lucas", "Phoebe",
        "Thomas", "Maya", "Finley", "Chloe", "Aiden", "Zara", "Daniel", "Imogen"
    ];

    private static readonly string[] LastNames =
    [
        "Bennett", "Patel", "Hughes", "Okafor", "Davies", "Khan", "Mitchell", "Wright",
        "Thompson", "Begum", "Clarke", "Kowalski", "Taylor", "Hussain", "Evans", "Brooks",
        "Walker", "Singh", "Roberts", "Green", "Hall", "Wood", "Turner", "Cooper",
        "Ward", "Morris", "Bell", "Murphy", "Bailey", "Carter", "Richardson", "Cox",
        "Howard", "Price", "Foster", "Sanders", "Jenkins", "Perry", "Powell", "Long"
    ];

    public static async Task EnsureSeededAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Schools.AnyAsync(ct))
        {
            return;
        }

        var passwordHash = PasswordHasher.Hash(DemoPassword);

        var schools = new List<School>
        {
            new() { Id = OakwoodId, Name = "Oakwood Academy", Urn = "142801", Phase = "Secondary", Town = "Reading" },
            new() { Id = BramptonId, Name = "Brampton High", Urn = "142802", Phase = "Secondary", Town = "Oxford" },
            new() { Id = RiversideId, Name = "Riverside College", Urn = "142803", Phase = "Secondary", Town = "Maidenhead" }
        };

        var users = new List<User>
        {
            new()
            {
                Id = TrustAdminId,
                Email = "trust.admin@tvat.org.uk",
                FullName = "Eleanor Shaw",
                PasswordHash = passwordHash,
                Role = UserRole.TrustAdmin,
                SchoolId = null
            },
            new()
            {
                Id = OakwoodAdminId,
                Email = "admin@oakwood.tvat.org.uk",
                FullName = "David Patel",
                PasswordHash = passwordHash,
                Role = UserRole.SchoolAdmin,
                SchoolId = OakwoodId
            },
            new()
            {
                Id = OakwoodTeacher1Id,
                Email = "s.clarke@oakwood.tvat.org.uk",
                FullName = "Sarah Clarke",
                PasswordHash = passwordHash,
                Role = UserRole.Teacher,
                SchoolId = OakwoodId
            },
            new()
            {
                Id = OakwoodTeacher2Id,
                Email = "m.reid@oakwood.tvat.org.uk",
                FullName = "Marcus Reid",
                PasswordHash = passwordHash,
                Role = UserRole.Teacher,
                SchoolId = OakwoodId
            },
            new()
            {
                Id = BramptonAdminId,
                Email = "admin@brampton.tvat.org.uk",
                FullName = "Hannah Owen",
                PasswordHash = passwordHash,
                Role = UserRole.SchoolAdmin,
                SchoolId = BramptonId
            },
            new()
            {
                Id = BramptonTeacherId,
                Email = "j.okafor@brampton.tvat.org.uk",
                FullName = "James Okafor",
                PasswordHash = passwordHash,
                Role = UserRole.Teacher,
                SchoolId = BramptonId
            },
            new()
            {
                Id = RiversideTeacherId,
                Email = "r.bhatia@riverside.tvat.org.uk",
                FullName = "Riya Bhatia",
                PasswordHash = passwordHash,
                Role = UserRole.Teacher,
                SchoolId = RiversideId
            }
        };

        var classes = new List<ClassGroup>
        {
            new() { Id = Oakwood9AMathsId, SchoolId = OakwoodId, Name = "9A Maths", YearGroup = 9, Subject = "Mathematics", TeacherId = OakwoodTeacher1Id },
            new() { Id = Oakwood10BMathsId, SchoolId = OakwoodId, Name = "10B Maths", YearGroup = 10, Subject = "Mathematics", TeacherId = OakwoodTeacher1Id },
            new() { Id = Oakwood8CEnglishId, SchoolId = OakwoodId, Name = "8C English", YearGroup = 8, Subject = "English", TeacherId = OakwoodTeacher2Id },
            new() { Id = Brampton9AScienceId, SchoolId = BramptonId, Name = "9A Science", YearGroup = 9, Subject = "Science", TeacherId = BramptonTeacherId },
            new() { Id = Brampton11BHistoryId, SchoolId = BramptonId, Name = "11B History", YearGroup = 11, Subject = "History", TeacherId = BramptonTeacherId },
            new() { Id = Riverside7ATutorId, SchoolId = RiversideId, Name = "7A Tutor", YearGroup = 7, Subject = "Pastoral", TeacherId = RiversideTeacherId },
            new() { Id = Riverside10AComputingId, SchoolId = RiversideId, Name = "10A Computing", YearGroup = 10, Subject = "Computer Science", TeacherId = RiversideTeacherId }
        };

        var rng = new Random(20261218);
        var students = new List<Student>();
        var studentCounter = 1;

        foreach (var cls in classes)
        {
            // 16 students per class => 112 students total across 3 schools
            for (var i = 0; i < 16; i++)
            {
                var first = FirstNames[(studentCounter * 13) % FirstNames.Length];
                var last = LastNames[(studentCounter * 17) % LastNames.Length];
                var upn = $"H8702026{studentCounter:D5}";

                students.Add(new Student
                {
                    Id = CreateDeterministicGuid($"student-{studentCounter}"),
                    SchoolId = cls.SchoolId,
                    ClassGroupId = cls.Id,
                    Upn = upn,
                    FirstName = first,
                    LastName = last,
                    YearGroup = cls.YearGroup
                });
                studentCounter++;
            }
        }

        // Seed 6 school weeks (30 weekdays) ending on the most recent weekday
        var schoolDays = GetRecentWeekdays(30);
        var attendanceMarks = new List<AttendanceMark>(students.Count * schoolDays.Count * 2);
        var nowUtc = DateTime.UtcNow;

        // Pick specific students to exhibit realistic persistent absence (<90%) across all 3 schools
        var persistentAbsenceIndices = new HashSet<int> { 2, 9, 21, 37, 51, 64, 83, 98 };

        for (var idx = 0; idx < students.Count; idx++)
        {
            var student = students[idx];
            var cls = classes.First(c => c.Id == student.ClassGroupId);
            var isPersistentAbsent = persistentAbsenceIndices.Contains(idx);

            // Give Brampton slightly lower baseline attendance and Riverside slightly higher for clear trust analytics
            var schoolAbsenceRate = student.SchoolId == BramptonId ? 0.065
                : student.SchoolId == OakwoodId ? 0.045
                : 0.032;

            var absenceProbability = isPersistentAbsent ? 0.17 : schoolAbsenceRate;

            foreach (var day in schoolDays)
            {
                foreach (var session in new[] { AttendanceSession.AM, AttendanceSession.PM })
                {
                    var roll = rng.NextDouble();
                    string code;
                    string? note = null;

                    if (roll < absenceProbability)
                    {
                        var reasonRoll = rng.NextDouble();
                        if (reasonRoll < 0.50)
                        {
                            code = "I";
                            note = "Parent phoned absence line";
                        }
                        else if (reasonRoll < 0.68)
                        {
                            code = "M";
                            note = "Medical appointment confirmed";
                        }
                        else if (reasonRoll < 0.85)
                        {
                            code = "O";
                            note = "Unauthorised — follow up with tutor";
                        }
                        else if (reasonRoll < 0.94)
                        {
                            code = "U";
                            note = "Arrived after register closed";
                        }
                        else
                        {
                            code = "N";
                            note = "Awaiting parent confirmation";
                        }
                    }
                    else if (roll < absenceProbability + 0.03)
                    {
                        code = "L";
                        note = "Arrived 6 mins late";
                    }
                    else
                    {
                        code = AttendanceCodes.PresentCodeFor(session);
                    }

                    attendanceMarks.Add(new AttendanceMark
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = student.SchoolId,
                        StudentId = student.Id,
                        ClassGroupId = student.ClassGroupId,
                        Date = day,
                        Session = session,
                        Code = code,
                        Note = note,
                        RecordedByUserId = cls.TeacherId,
                        UpdatedAtUtc = day.ToDateTime(session == AttendanceSession.AM ? new TimeOnly(9, 10) : new TimeOnly(13, 35), DateTimeKind.Utc)
                    });
                }
            }
        }

        // Seed realistic behaviour incidents across all 3 schools
        var incidentTemplates = new (IncidentCategory Category, IncidentSeverity Severity, string Summary, IncidentStatus Status)[]
        {
            (IncidentCategory.Positive, IncidentSeverity.Low, "Led peer revision group before mock assessment and supported two classmates.", IncidentStatus.Resolved),
            (IncidentCategory.Disruption, IncidentSeverity.Medium, "Repeatedly talking over teacher explanation despite two verbal warnings; moved seats.", IncidentStatus.Open),
            (IncidentCategory.Homework, IncidentSeverity.Low, "Weekly algebra worksheet not submitted on due date; detention booked for Thursday.", IncidentStatus.Reviewed),
            (IncidentCategory.Safeguarding, IncidentSeverity.High, "Student appeared distressed after morning break; referred to Designated Safeguarding Lead.", IncidentStatus.Open),
            (IncidentCategory.Positive, IncidentSeverity.Low, "Outstanding practical lab report and tidied shared equipment without being asked.", IncidentStatus.Resolved),
            (IncidentCategory.Disruption, IncidentSeverity.High, "Refused to follow corridor instructions and walked out of lesson; pastoral team notified.", IncidentStatus.Reviewed),
            (IncidentCategory.Homework, IncidentSeverity.Medium, "Third consecutive incomplete homework set; letter drafted for parents.", IncidentStatus.Open),
            (IncidentCategory.Positive, IncidentSeverity.Low, "Volunteered to guide Year 6 visitors during open evening.", IncidentStatus.Resolved),
            (IncidentCategory.Disruption, IncidentSeverity.Low, "Using mobile phone under desk during silent reading; device confiscated until 3:15pm.", IncidentStatus.Resolved),
            (IncidentCategory.Safeguarding, IncidentSeverity.Medium, "Concern raised regarding persistent Monday morning lateness; pastoral check-in requested.", IncidentStatus.Reviewed)
        };

        var incidents = new List<BehaviourIncident>();
        var auditEvents = new List<AuditEvent>();

        for (var i = 0; i < 30; i++)
        {
            // Step by 11 (coprime with 112) so incidents spread evenly across all 7 classes & all 3 schools
            var student = students[(i * 11 + 2) % students.Count];
            var cls = classes.First(c => c.Id == student.ClassGroupId);
            var teacher = users.First(u => u.Id == cls.TeacherId);
            var tpl = incidentTemplates[i % incidentTemplates.Length];
            var createdAt = nowUtc.AddDays(-(i % 18)).AddHours(-(i % 6));

            var incident = new BehaviourIncident
            {
                Id = CreateDeterministicGuid($"incident-{i + 1}"),
                SchoolId = student.SchoolId,
                StudentId = student.Id,
                Category = tpl.Category,
                Severity = tpl.Severity,
                Summary = tpl.Summary,
                Status = tpl.Status,
                RecordedByUserId = teacher.Id,
                CreatedAtUtc = createdAt,
                UpdatedAtUtc = createdAt
            };

            incidents.Add(incident);

            // Seed varied audit entries across all 3 schools
            if (i is 0 or 6 or 8)
            {
                auditEvents.Add(new AuditEvent
                {
                    Id = Guid.NewGuid(),
                    SchoolId = incident.SchoolId,
                    ActorUserId = teacher.Id,
                    ActorEmail = teacher.Email,
                    Action = "BehaviourIncident.Created",
                    EntityType = nameof(BehaviourIncident),
                    EntityId = incident.Id.ToString(),
                    DetailsJson = JsonSerializer.Serialize(new
                    {
                        student = student.FullName,
                        category = incident.Category.ToString(),
                        severity = incident.Severity.ToString(),
                        status = incident.Status.ToString()
                    }),
                    OccurredAtUtc = createdAt
                });
            }
            else if (i is 2 or 5)
            {
                var admin = incident.SchoolId == OakwoodId
                    ? users.First(u => u.Id == OakwoodAdminId)
                    : users.First(u => u.Id == BramptonAdminId);

                auditEvents.Add(new AuditEvent
                {
                    Id = Guid.NewGuid(),
                    SchoolId = incident.SchoolId,
                    ActorUserId = admin.Id,
                    ActorEmail = admin.Email,
                    Action = "BehaviourIncident.Updated",
                    EntityType = nameof(BehaviourIncident),
                    EntityId = incident.Id.ToString(),
                    DetailsJson = JsonSerializer.Serialize(new
                    {
                        student = student.FullName,
                        previousStatus = "Open",
                        newStatus = incident.Status.ToString(),
                        previousSeverity = incident.Severity.ToString(),
                        newSeverity = incident.Severity.ToString()
                    }),
                    OccurredAtUtc = createdAt.AddHours(2)
                });
            }
        }

        // Seed realistic register save & amendment audit events across all 3 schools
        var latestDay = schoolDays[^1];
        var previousDay = schoolDays[^2];

        auditEvents.AddRange(
        [
            new AuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = OakwoodId,
                ActorUserId = OakwoodAdminId,
                ActorEmail = "admin@oakwood.tvat.org.uk",
                Action = "AttendanceRegister.Amended",
                EntityType = nameof(AttendanceMark),
                EntityId = $"{Oakwood9AMathsId}:{latestDay:yyyy-MM-dd}:AM",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    className = "9A Maths",
                    date = latestDay.ToString("yyyy-MM-dd"),
                    session = "AM",
                    created = 0,
                    updated = 1,
                    unchanged = 15,
                    amendedMarks = new[]
                    {
                        new { student = students[2].FullName, previousCode = "N", newCode = "I" }
                    }
                }),
                OccurredAtUtc = nowUtc.AddMinutes(-35)
            },
            new AuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = BramptonId,
                ActorUserId = BramptonTeacherId,
                ActorEmail = "j.okafor@brampton.tvat.org.uk",
                Action = "AttendanceRegister.Saved",
                EntityType = nameof(AttendanceMark),
                EntityId = $"{Brampton9AScienceId}:{latestDay:yyyy-MM-dd}:AM",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    className = "9A Science",
                    date = latestDay.ToString("yyyy-MM-dd"),
                    session = "AM",
                    created = 16,
                    updated = 0,
                    unchanged = 0
                }),
                OccurredAtUtc = nowUtc.AddHours(-2)
            },
            new AuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = RiversideId,
                ActorUserId = RiversideTeacherId,
                ActorEmail = "r.bhatia@riverside.tvat.org.uk",
                Action = "AttendanceRegister.Saved",
                EntityType = nameof(AttendanceMark),
                EntityId = $"{Riverside7ATutorId}:{latestDay:yyyy-MM-dd}:PM",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    className = "7A Tutor",
                    date = latestDay.ToString("yyyy-MM-dd"),
                    session = "PM",
                    created = 16,
                    updated = 0,
                    unchanged = 0
                }),
                OccurredAtUtc = nowUtc.AddHours(-3)
            },
            new AuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = BramptonId,
                ActorUserId = BramptonAdminId,
                ActorEmail = "admin@brampton.tvat.org.uk",
                Action = "AttendanceRegister.Amended",
                EntityType = nameof(AttendanceMark),
                EntityId = $"{Brampton11BHistoryId}:{previousDay:yyyy-MM-dd}:AM",
                DetailsJson = JsonSerializer.Serialize(new
                {
                    className = "11B History",
                    date = previousDay.ToString("yyyy-MM-dd"),
                    session = "AM",
                    created = 0,
                    updated = 1,
                    unchanged = 15,
                    amendedMarks = new[]
                    {
                        new { student = students[65].FullName, previousCode = "O", newCode = "M" }
                    }
                }),
                OccurredAtUtc = nowUtc.AddDays(-1).AddHours(-1)
            }
        ]);

        await db.Schools.AddRangeAsync(schools, ct);
        await db.Users.AddRangeAsync(users, ct);
        await db.ClassGroups.AddRangeAsync(classes, ct);
        await db.Students.AddRangeAsync(students, ct);
        await db.AttendanceMarks.AddRangeAsync(attendanceMarks, ct);
        await db.BehaviourIncidents.AddRangeAsync(incidents, ct);
        await db.AuditEvents.AddRangeAsync(auditEvents, ct);

        await db.SaveChangesAsync(ct);
    }

    public static List<DateOnly> GetRecentWeekdays(int count)
    {
        var days = new List<DateOnly>(count);
        var cursor = DateOnly.FromDateTime(DateTime.UtcNow);

        while (days.Count < count)
        {
            if (cursor.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                days.Add(cursor);
            }

            cursor = cursor.AddDays(-1);
        }

        days.Reverse();
        return days;
    }

    private static Guid CreateDeterministicGuid(string key)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key));
        return new Guid(bytes[..16]);
    }
}
