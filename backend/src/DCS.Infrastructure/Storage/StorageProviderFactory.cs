using DCS.Application.Interfaces;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Storage;

/// <summary>
/// Reads the active storage provider from system_settings and returns the correct
/// <see cref="IFileStorageProvider"/> implementation. Registered as scoped.
/// </summary>
public class StorageProviderFactory
{
    private readonly DcsDbContext    _db;
    private readonly IServiceProvider _sp;

    public StorageProviderFactory(DcsDbContext db, IServiceProvider sp)
    {
        _db = db;
        _sp = sp;
    }

    public async Task<IFileStorageProvider> GetActiveProviderAsync(CancellationToken ct = default)
    {
        var setting = await _db.SystemSettings
                               .FirstOrDefaultAsync(s => s.Key == "storage.provider", ct);

        var provider = setting?.Value?.Trim().ToUpperInvariant() ?? "S3";

        return provider switch
        {
            "LOCAL"      => _sp.GetRequiredService<LocalFileStorageProvider>(),
            "SHAREPOINT" => _sp.GetRequiredService<SharePointFileStorageProvider>(),
            _            => _sp.GetRequiredService<S3FileStorageProvider>(),
        };
    }
}

/// <summary>
/// Delegating IFileStorageProvider that reads the active provider at runtime.
/// This is the implementation registered in DI as <see cref="IFileStorageProvider"/>.
/// </summary>
public class DelegatingStorageProvider : IFileStorageProvider
{
    private readonly StorageProviderFactory _factory;

    public DelegatingStorageProvider(StorageProviderFactory factory) => _factory = factory;

    private async Task<IFileStorageProvider> GetAsync(CancellationToken ct)
        => await _factory.GetActiveProviderAsync(ct);

    public async Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType, string? prefix = null, CancellationToken ct = default)
        => await (await GetAsync(ct)).UploadAsync(content, fileName, contentType, prefix, ct);

    public async Task<Stream> DownloadAsync(string objectKey, CancellationToken ct = default)
        => await (await GetAsync(ct)).DownloadAsync(objectKey, ct);

    public async Task DeleteAsync(string objectKey, CancellationToken ct = default)
        => await (await GetAsync(ct)).DeleteAsync(objectKey, ct);

    public async Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct = default)
        => await (await GetAsync(ct)).GetPresignedUrlAsync(objectKey, expiry, ct);

    public async Task MoveToArchiveAsync(string objectKey, CancellationToken ct = default)
        => await (await GetAsync(ct)).MoveToArchiveAsync(objectKey, ct);
}
