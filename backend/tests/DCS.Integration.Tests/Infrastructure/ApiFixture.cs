using System.Net.Http.Headers;
using DCS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace DCS.Integration.Tests.Infrastructure;

/// <summary>
/// Web application factory that replaces the real PostgreSQL connection with
/// a Testcontainers instance and replaces authentication with a test scheme.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("dcs_test_api")
        .WithUsername("dcs_api")
        .WithPassword("api_password")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace the real DbContext with one pointing at the test container
            services.RemoveAll<DbContextOptions<DcsDbContext>>();
            services.RemoveAll<DcsDbContext>();

            services.AddDbContext<DcsDbContext>(opts =>
                opts.UseNpgsql(_postgres.GetConnectionString(),
                    o => o.MigrationsAssembly("DCS.Infrastructure")));

            // Replace authentication with a test scheme
            services.AddAuthentication("Test")
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });

            // Run migrations at startup
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DcsDbContext>();
            db.Database.Migrate();
        });

        builder.UseEnvironment("Test");
    }

    public HttpClient CreateAuthenticatedClient(
        string userId   = "00000000-0000-0000-0000-000000000001",
        string userName = "Test User",
        string[] roles  = null!)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Test", $"{userId}|{userName}|{string.Join(",", roles ?? ["doc:create", "read:internal"])}");
        return client;
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }
}
