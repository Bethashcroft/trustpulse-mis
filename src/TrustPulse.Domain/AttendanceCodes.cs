namespace TrustPulse.Domain;

public sealed record AttendanceCodeDefinition(
    string Code,
    string Label,
    string Category,
    bool CountsAsPresent,
    AttendanceSession? SessionOnly = null);

public static class AttendanceCodes
{
    public static IReadOnlyList<AttendanceCodeDefinition> All { get; } =
    [
        new("/", "Present (AM)", "Present", CountsAsPresent: true, SessionOnly: AttendanceSession.AM),
        new("\\", "Present (PM)", "Present", CountsAsPresent: true, SessionOnly: AttendanceSession.PM),
        new("L", "Late (before register closed)", "Present", CountsAsPresent: true),
        new("I", "Illness", "Authorised Absence", CountsAsPresent: false),
        new("M", "Medical or dental appointment", "Authorised Absence", CountsAsPresent: false),
        new("U", "Late (after register closed)", "Unauthorised Absence", CountsAsPresent: false),
        new("O", "Unauthorised absence", "Unauthorised Absence", CountsAsPresent: false),
        new("N", "Reason not yet established", "Unauthorised Absence", CountsAsPresent: false)
    ];

    private static readonly Dictionary<string, AttendanceCodeDefinition> ByCode =
        All.ToDictionary(c => c.Code, StringComparer.Ordinal);

    public static bool TryGet(string code, out AttendanceCodeDefinition definition) =>
        ByCode.TryGetValue(code, out definition!);

    public static bool IsValidForSession(string code, AttendanceSession session)
    {
        if (!ByCode.TryGetValue(code, out var def))
        {
            return false;
        }

        return def.SessionOnly is null || def.SessionOnly == session;
    }

    public static bool CountsAsPresent(string code) =>
        ByCode.TryGetValue(code, out var def) && def.CountsAsPresent;

    public static string PresentCodeFor(AttendanceSession session) =>
        session == AttendanceSession.AM ? "/" : "\\";
}
