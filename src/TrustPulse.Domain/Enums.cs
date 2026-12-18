namespace TrustPulse.Domain;

public enum UserRole
{
    TrustAdmin = 1,
    SchoolAdmin = 2,
    Teacher = 3
}

public enum AttendanceSession
{
    AM = 1,
    PM = 2
}

public enum IncidentCategory
{
    Positive = 1,
    Disruption = 2,
    Homework = 3,
    Safeguarding = 4
}

public enum IncidentSeverity
{
    Low = 1,
    Medium = 2,
    High = 3
}

public enum IncidentStatus
{
    Open = 1,
    Reviewed = 2,
    Resolved = 3
}
