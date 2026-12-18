using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TrustPulse.Api.Auth;
using TrustPulse.Api.Endpoints;
using TrustPulse.Api.Services;
using TrustPulse.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtAccessor) =>
    {
        var jwt = jwtAccessor.Value;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebDev", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5080", "http://localhost:5081")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var useInMemory = string.Equals(
        config["Database:Provider"],
        "InMemory",
        StringComparison.OrdinalIgnoreCase);

    if (useInMemory)
    {
        options.UseInMemoryDatabase("TrustPulseLocalDemo");
    }
    else
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        options.UseNpgsql(connectionString);
    }
});

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<TenantAccessService>();
builder.Services.AddScoped<AuditService>();

var app = builder.Build();

// Refuse to boot in Production with the placeholder dev signing key or a weak key (< 32 bytes)
if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    var configuredJwt = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
    if (string.IsNullOrWhiteSpace(configuredJwt.SigningKey)
        || configuredJwt.SigningKey.Length < 32
        || configuredJwt.SigningKey.Contains("Change-In-Production", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "A strong production Jwt:SigningKey (at least 32 characters) must be configured via environment variables or secret store.");
    }
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("WebDev");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    return canConnect
        ? Results.Ok(new { status = "healthy", service = "TrustPulse.Api" })
        : Results.Problem(title: "Database unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
})
.AllowAnonymous();

app.MapAuthEndpoints();
app.MapDirectoryEndpoints();
app.MapRegisterEndpoints();
app.MapIncidentEndpoints();
app.MapAnalyticsEndpoints();

// Initialize schema and seed deterministic UK MAT demo data on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await SeedData.EnsureSeededAsync(db);
}

app.Run();

public partial class Program;
