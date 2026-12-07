using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;

namespace RuTeams.Infrastructure.Files;

public sealed class OrphanFileCleanupService(
    IServiceScopeFactory scopeFactory,
    IFileStorage fileStorage,
    IOptions<FileStorageOptions> options,
    TimeProvider timeProvider,
    ILogger<OrphanFileCleanupService> logger) : BackgroundService
{
    private const int BatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, options.Value.CleanupIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            var cutoff = timeProvider.GetUtcNow().UtcDateTime.AddHours(-options.Value.OrphanRetentionHours);

            var orphans = await db.StoredFiles
                .Where(f => f.PostId == null
                    && f.AssignmentId == null
                    && f.CommentId == null
                    && f.SubmissionId == null
                    && f.CreatedAtUtc < cutoff)
                .OrderBy(f => f.CreatedAtUtc)
                .Take(BatchSize)
                .ToListAsync(ct);

            foreach (var file in orphans)
            {
                try
                {
                    await fileStorage.DeleteAsync(file.RelativePath, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Failed to delete orphan file {RelativePath}", file.RelativePath);
                }
            }

            db.StoredFiles.RemoveRange(orphans);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);

            if (orphans.Count > 0)
                logger.LogInformation("Removed {Count} orphan file(s) older than {Cutoff:O}", orphans.Count, cutoff);

            return orphans.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Orphan file cleanup failed");
            return 0;
        }
    }
}