using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using TrustPulse.Api.Contracts;
using TrustPulse.Infrastructure.Data;
using Xunit;

namespace TrustPulse.Api.Tests;

public sealed class TrustPulseWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly bool _useInMemory =
        string.Equals(Environment.GetEnvironmentVariable("TRUSTPULSE_TEST_DB"), "inmemory", StringComparison.OrdinalIgnoreCase);

    private readonly string _inMemoryDbName = $"trustpulse_test_{Guid.NewGuid():N}";
    private PostgreSqlContainer? _postgres;

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task InitializeAsync()
    {
        if (!_useInMemory)
        {
            _postgres = new PostgreSqlBuilder("postgres:16-alpine")
                .WithDatabase("trustpulse_test")
                .WithUsername("trustpulse")
                .WithPassword("trustpulse")
                .Build();
            await _postgres.StartAsync();
        }
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgres?.GetConnectionString()
                    ?? "Host=localhost;Database=trustpulse_inmemory",
                ["Jwt:Issuer"] = "TrustPulse",
                ["Jwt:Audience"] = "TrustPulse.Web",
                ["Jwt:SigningKey"] = "TrustPulse-Test-Signing-Key-Must-Be-At-Least-32-Chars-Long!"
            });
        });

        if (_useInMemory)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                // Remove Npgsql-specific EF internal option configurations registered by AddDbContext
                var dbContextRegistrations = services
                    .Where(d => d.ServiceType.FullName?.Contains("AppDbContext", StringComparison.Ordinal) == true)
                    .ToList();
                foreach (var reg in dbContextRegistrations)
                {
                    services.Remove(reg);
                }

                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_inMemoryDbName));
            });
        }
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password = SeedData.DemoPassword)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize login response.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }
}

[CollectionDefinition(Name)]
public sealed class TrustPulseCollection : ICollectionFixture<TrustPulseWebFactory>
{
    public const string Name = "TrustPulseIntegration";
}
