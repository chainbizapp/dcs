using DCS.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DCS.Integration.Tests.Infrastructure;

/// <summary>
/// Extends ApiFactory for end-to-end lifecycle tests by replacing the real
/// file storage provider with an in-memory stub (no S3/SharePoint needed).
/// </summary>
public class E2EApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            // Replace the real (delegating) storage provider with a stub
            services.RemoveAll<IFileStorageProvider>();
            services.AddSingleton<IFileStorageProvider, StubFileStorageProvider>();
        });
    }
}

[CollectionDefinition("E2E")]
public class E2ECollection : ICollectionFixture<E2EApiFactory>;
