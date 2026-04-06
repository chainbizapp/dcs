using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace DCS.Integration.Tests.Infrastructure;

/// <summary>
/// xUnit collection fixture that starts a PostgreSQL container once for the entire test collection.
/// </summary>
public class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("dcs_test")
        .WithUsername("dcs_test")
        .WithPassword("test_password")
        .Build();

    public DcsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DcsDbContext>()
            .UseNpgsql(_container.GetConnectionString(),
                o => o.MigrationsAssembly("DCS.Infrastructure"))
            .Options;

        return new DcsDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Apply migrations to the fresh container database
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>;

[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
