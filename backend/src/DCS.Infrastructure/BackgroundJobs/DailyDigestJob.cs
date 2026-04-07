using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.BackgroundJobs;

/// <summary>
/// Hosted service that runs daily at 08:00 UTC.
/// Finds all documents that became Effective in the last 24 hours and sends
/// each active user a digest email listing new publications they can access.
/// Controlled by the environment flag DIGEST_JOB_ENABLED=true.
/// </summary>
public class DailyDigestJob : BackgroundService
{
    private readonly IServiceScopeFactory    _scopeFactory;
    private readonly ILogger<DailyDigestJob> _logger;
    private readonly bool _enabled;

    public DailyDigestJob(IServiceScopeFactory scopeFactory, ILogger<DailyDigestJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
        _enabled      = string.Equals(
            Environment.GetEnvironmentVariable("DIGEST_JOB_ENABLED"),
            "true",
            StringComparison.OrdinalIgnoreCase);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("DailyDigestJob is disabled (DIGEST_JOB_ENABLED != true). Skipping.");
            return;
        }

        _logger.LogInformation("DailyDigestJob started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now      = DateTime.UtcNow;
            var nextRun  = now.Date.AddHours(8);
            if (now >= nextRun) nextRun = nextRun.AddDays(1);

            try { await Task.Delay(nextRun - now, stoppingToken); }
            catch (OperationCanceledException) { break; }

            if (stoppingToken.IsCancellationRequested) break;

            await RunDigestAsync(stoppingToken);
        }

        _logger.LogInformation("DailyDigestJob stopped.");
    }

    private async Task RunDigestAsync(CancellationToken ct)
    {
        _logger.LogInformation("DailyDigestJob executing at {Time}", DateTimeOffset.UtcNow);

        using var scope  = _scopeFactory.CreateScope();
        var db           = scope.ServiceProvider.GetRequiredService<DcsDbContext>();
        var userRepo     = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        // Documents that became Effective in the last 24 h
        var since = DateTimeOffset.UtcNow.AddHours(-24);
        var newDocs = await db.Documents
            .Include(d => d.ActiveVersion)
            .Where(d => d.State == DCS.Domain.Enums.DocumentState.Effective
                     && d.UpdatedAt >= since)
            .OrderBy(d => d.DocumentCode)
            .ToListAsync(ct);

        if (newDocs.Count == 0)
        {
            _logger.LogInformation("DailyDigestJob: no new effective documents today.");
            return;
        }

        _logger.LogInformation("DailyDigestJob: {Count} newly effective documents to digest.", newDocs.Count);

        var users = await userRepo.GetAllActiveUsersAsync(ct);

        // Build email body once (we send the same digest to everyone for simplicity;
        // confidential / restricted docs are intentionally omitted from the email body
        // to avoid leaking information—recipients can check the app for full details).
        var publicDocs = newDocs
            .Where(d => d.ConfidentialityLevel is "public" or "internal")
            .ToList();

        if (publicDocs.Count == 0)
        {
            _logger.LogInformation("DailyDigestJob: all new documents are confidential/restricted — skipping email digest.");
            return;
        }

        var subject  = $"[DCS] {publicDocs.Count} New Document{(publicDocs.Count > 1 ? "s" : "")} Published Today";
        var bodyHtml = BuildDigestHtml(publicDocs);

        int sent = 0;
        foreach (var user in users)
        {
            var emailAddr = user.NotificationEmail ?? user.Email;
            if (string.IsNullOrWhiteSpace(emailAddr)) continue;

            await notifService.SendEmailAsync(emailAddr, subject, bodyHtml, ct);
            sent++;
        }

        _logger.LogInformation("DailyDigestJob: digest sent to {Count} users.", sent);
    }

    private static string BuildDigestHtml(
        IEnumerable<DCS.Domain.Entities.Document> docs)
    {
        var rows = string.Concat(docs.Select(d =>
            $"""
            <tr>
              <td style="padding:8px 12px;border-bottom:1px solid #e5e7eb;font-family:monospace;font-size:13px;color:#6b7280">{System.Net.WebUtility.HtmlEncode(d.DocumentCode)}</td>
              <td style="padding:8px 12px;border-bottom:1px solid #e5e7eb;font-size:14px;font-weight:600;color:#111827">{System.Net.WebUtility.HtmlEncode(d.Title)}</td>
              <td style="padding:8px 12px;border-bottom:1px solid #e5e7eb;font-size:12px;color:#6b7280;text-transform:capitalize">{System.Net.WebUtility.HtmlEncode(d.ConfidentialityLevel)}</td>
            </tr>
            """));

        return $"""
            <!DOCTYPE html>
            <html>
            <body style="margin:0;padding:0;background:#f9fafb;font-family:system-ui,-apple-system,sans-serif">
              <table width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;margin:32px auto;background:#ffffff;border-radius:12px;border:1px solid #e5e7eb;overflow:hidden">
                <tr>
                  <td style="background:#1d4ed8;padding:24px 32px">
                    <p style="margin:0;font-size:11px;font-weight:700;letter-spacing:.08em;text-transform:uppercase;color:#93c5fd">Document Control System</p>
                    <h1 style="margin:4px 0 0;font-size:22px;color:#ffffff">Daily Publication Digest</h1>
                    <p style="margin:4px 0 0;font-size:13px;color:#bfdbfe">{DateTimeOffset.UtcNow:d MMMM yyyy}</p>
                  </td>
                </tr>
                <tr>
                  <td style="padding:24px 32px">
                    <p style="margin:0 0 16px;font-size:14px;color:#374151">
                      The following documents were published today. Log in to the Document Control System to review them.
                    </p>
                    <table width="100%" cellpadding="0" cellspacing="0" style="border:1px solid #e5e7eb;border-radius:8px;overflow:hidden">
                      <thead>
                        <tr style="background:#f3f4f6">
                          <th style="padding:8px 12px;text-align:left;font-size:11px;font-weight:700;letter-spacing:.05em;text-transform:uppercase;color:#6b7280">Code</th>
                          <th style="padding:8px 12px;text-align:left;font-size:11px;font-weight:700;letter-spacing:.05em;text-transform:uppercase;color:#6b7280">Title</th>
                          <th style="padding:8px 12px;text-align:left;font-size:11px;font-weight:700;letter-spacing:.05em;text-transform:uppercase;color:#6b7280">Level</th>
                        </tr>
                      </thead>
                      <tbody>{rows}</tbody>
                    </table>
                  </td>
                </tr>
                <tr>
                  <td style="padding:16px 32px 24px;border-top:1px solid #f3f4f6">
                    <p style="margin:0;font-size:12px;color:#9ca3af">
                      You are receiving this email because you are an active user of the Document Control System.
                      This digest only includes public and internal documents.
                    </p>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }
}
