namespace TrustPulse.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "TrustPulse";
    public string Audience { get; set; } = "TrustPulse.Web";
    public string SigningKey { get; set; } = "TrustPulse-Dev-Signing-Key-Change-In-Production-2026!!";
    public int ExpiryMinutes { get; set; } = 480;
}
