using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DCS.Infrastructure.Persistence;

/// <summary>
/// Used by EF Core tooling (dotnet ef migrations add / update) at design time.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DcsDbContext>
{
    public DcsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("DCS_ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=myappdb;Username=postgres;Password=MyStrongPassword";

        var options = new DbContextOptionsBuilder<DcsDbContext>()
            .UseNpgsql(connectionString, o => o.MigrationsAssembly("DCS.Infrastructure"))
            .Options;

        return new DcsDbContext(options);
    }
}
