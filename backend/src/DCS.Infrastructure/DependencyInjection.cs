using Amazon.S3;
using DCS.Application.Documents;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using DCS.Infrastructure.BackgroundJobs;
using DCS.Infrastructure.Persistence;
using DCS.Infrastructure.Persistence.Repositories;
using DCS.Infrastructure.Services;
using DCS.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DCS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        var dataSource = new NpgsqlDataSourceBuilder(connectionString)
            .EnableDynamicJson()
            .Build();

        services.AddDbContext<DcsDbContext>(options =>
            options.UseNpgsql(dataSource,
                npgsql => npgsql.MigrationsAssembly("DCS.Infrastructure")));

        // Repositories
        services.AddScoped<IDocumentRepository,        DocumentRepository>();
        services.AddScoped<IDocumentVersionRepository, DocumentVersionRepository>();
        services.AddScoped<IFileReferenceRepository,   FileReferenceRepository>();
        services.AddScoped<IWorkflowRepository,        WorkflowRepository>();
        services.AddScoped<IAuditLogRepository,        AuditLogRepository>();
        services.AddScoped<IUserRepository,            UserRepository>();
        services.AddScoped<IDepartmentRepository,      DepartmentRepository>();
        services.AddScoped<INotificationRepository,    NotificationRepository>();
        services.AddScoped<IDocumentCategoryRepository, DocumentCategoryRepository>();
        services.AddScoped<IDocumentSequenceRepository, DocumentSequenceRepository>();
        services.AddScoped<IDashboardRepository,        DashboardRepository>();
        services.AddScoped<ISystemSettingRepository,   SystemSettingRepository>();
        services.AddScoped<IRoleRepository,            RoleRepository>();

        // Unit of work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Storage
        services.AddDefaultAWSOptions(configuration.GetAWSOptions());
        services.AddAWSService<IAmazonS3>();
        services.AddScoped<S3FileStorageProvider>();
        services.AddScoped<SharePointFileStorageProvider>();
        services.AddScoped<LocalFileStorageProvider>();
        services.AddScoped<StorageProviderFactory>();
        services.AddScoped<IFileStorageProvider, DelegatingStorageProvider>();

        // Services
        services.AddScoped<INotificationService, NotificationService>();

        // Document conversion (Gotenberg → LibreOffice headless)
        var gotenbergUrl = configuration["Gotenberg:BaseUrl"] ?? "http://localhost:3000";
        services.AddHttpClient<IDocumentConversionService, GotenbergConversionService>(client =>
        {
            client.BaseAddress = new Uri(gotenbergUrl);
            client.Timeout     = TimeSpan.FromMinutes(2);
        });

        // Application domain services
        services.AddScoped<DataSeeder>();
        services.AddScoped<MandatoryDocumentSeeder>();
        // Background jobs
        services.AddHostedService<ReviewReminderJob>();
        services.AddHostedService<DailyDigestJob>();

        return services;
    }
}
