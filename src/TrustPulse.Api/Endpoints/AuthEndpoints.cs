using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Contracts;
using TrustPulse.Domain;
using TrustPulse.Infrastructure.Data;
using TrustPulse.Infrastructure.Security;

namespace TrustPulse.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", async (
            LoginRequest request,
            AppDbContext db,
            JwtTokenService tokenService,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.Problem(
                    title: "Invalid credentials",
                    detail: "Email and password are required.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await db.Users
                .Include(u => u.School)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);

            if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            {
                return Results.Problem(
                    title: "Authentication failed",
                    detail: "Invalid email address or password.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var (token, expiresAtUtc) = tokenService.CreateToken(user);

            var profile = new UserProfileDto(
                user.Id,
                user.Email,
                user.FullName,
                user.Role.ToString(),
                user.SchoolId,
                user.School?.Name);

            return Results.Ok(new LoginResponse(token, expiresAtUtc, profile));
        })
        .AllowAnonymous();

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var currentUser = CurrentUser.FromPrincipal(principal);
            var user = await db.Users
                .AsNoTracking()
                .Include(u => u.School)
                .FirstOrDefaultAsync(u => u.Id == currentUser.UserId, ct);

            if (user is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new UserProfileDto(
                user.Id,
                user.Email,
                user.FullName,
                user.Role.ToString(),
                user.SchoolId,
                user.School?.Name));
        })
        .RequireAuthorization();

        group.MapGet("/demo-accounts", () =>
        {
            IReadOnlyList<DemoAccountDto> accounts =
            [
                new("trust.admin@tvat.org.uk", "Eleanor Shaw", nameof(UserRole.TrustAdmin), "All 3 schools (Trust-wide)"),
                new("admin@oakwood.tvat.org.uk", "David Patel", nameof(UserRole.SchoolAdmin), "Oakwood Academy only"),
                new("s.clarke@oakwood.tvat.org.uk", "Sarah Clarke", nameof(UserRole.Teacher), "Oakwood — 9A & 10B Maths only")
            ];
            return Results.Ok(accounts);
        })
        .AllowAnonymous();
    }
}
