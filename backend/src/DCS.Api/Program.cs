using DCS.Api.Authorization;
using DCS.Api.Middleware;
using DCS.Api.Services;
using DCS.Application;
using DCS.Application.Interfaces;
using DCS.Infrastructure;
using DCS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;
using Serilog;
using Serilog.Formatting.Compact;

// ─── Bootstrap logger (before host is built) ────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting DCS API");

    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(new CompactJsonFormatter()));

    // ─── Authentication — Microsoft Entra ID (JWT Bearer) ───────────────────
    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(builder.Configuration, "AzureAd");

    builder.Services.AddScoped<IAuthorizationHandler, HasPermissionHandler>();

    builder.Services.AddAuthorization(opts =>
    {
        opts.AddPolicy(Policies.CanCreateDocument,  p => p.AddRequirements(new HasPermissionRequirement("doc:create")));
        opts.AddPolicy(Policies.CanEditDocument,    p => p.AddRequirements(new HasPermissionRequirement("doc:edit")));
        opts.AddPolicy(Policies.CanDeleteDocument,  p => p.AddRequirements(new HasPermissionRequirement("doc:delete")));
        opts.AddPolicy(Policies.CanUploadVersion,   p => p.AddRequirements(new HasPermissionRequirement("doc:create")));
        opts.AddPolicy(Policies.CanSubmitForReview, p => p.AddRequirements(new HasPermissionRequirement("doc:submit")));
        opts.AddPolicy(Policies.CanReview,          p => p.AddRequirements(new HasPermissionRequirement("doc:review")));
        opts.AddPolicy(Policies.CanApprove,         p => p.AddRequirements(new HasPermissionRequirement("doc:approve")));
        opts.AddPolicy(Policies.CanMarkEffective,   p => p.AddRequirements(new HasPermissionRequirement("doc:approve")));
        opts.AddPolicy(Policies.CanMarkObsolete,    p => p.AddRequirements(new HasPermissionRequirement("doc:obsolete", "doc:approve")));
        opts.AddPolicy(Policies.CanViewAuditLog,    p => p.AddRequirements(new HasPermissionRequirement("audit:view")));
        opts.AddPolicy(Policies.CanExportAuditLog,  p => p.AddRequirements(new HasPermissionRequirement("audit:export")));
        opts.AddPolicy(Policies.CanManageAdmin,     p => p.AddRequirements(new HasPermissionRequirement("admin:all")));
        opts.AddPolicy(Policies.CanManageUsers,     p => p.AddRequirements(new HasPermissionRequirement("user:manage", "admin:all")));
    });

    // ─── Application + Infrastructure layers ────────────────────────────────
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // ─── HTTP plumbing ───────────────────────────────────────────────────────
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

    builder.Services.AddControllers();
    builder.Services.AddOpenApi();

    // ─── CORS ────────────────────────────────────────────────────────────────
    var corsOrigins = builder.Configuration
        .GetValue<string>("CORS_ALLOWED_ORIGINS", "http://localhost:3000,http://127.0.0.1:3000")!
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    builder.Services.AddCors(opts =>
        opts.AddDefaultPolicy(policy => policy
            .WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

    // ─── Build ───────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ─── Run migrations + seed on startup ───────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
        await seeder.SeedAsync();
    }

    // ─── Middleware pipeline ─────────────────────────────────────────────────
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<GlobalExceptionMiddleware>();

    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.UseCors();
    app.UseAuthentication();
    app.UseMiddleware<UserProvisioningMiddleware>();
    app.UseAuthorization();

    app.MapControllers();

    // Health check endpoint
    app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }))
       .AllowAnonymous();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "DCS API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// Needed for WebApplicationFactory in integration tests
public partial class Program { }
