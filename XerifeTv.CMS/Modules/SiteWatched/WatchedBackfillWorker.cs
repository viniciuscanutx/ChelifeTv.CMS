using MongoDB.Driver;
using XerifeTv.CMS.Modules.Series.Interfaces;
using XerifeTv.CMS.Modules.SiteWatchProgress;
using XerifeTv.CMS.Modules.SiteWatchProgress.Interfaces;
using XerifeTv.CMS.Modules.SiteWatched.Interfaces;

namespace XerifeTv.CMS.Modules.SiteWatched;

// Roda uma única vez (lock no Mongo): marca como assistido o que já tinha progresso antes da funcionalidade
public sealed class WatchedBackfillWorker(
    IServiceScopeFactory _scopeFactory,
    ILogger<WatchedBackfillWorker> _logger) : BackgroundService
{
    private const string MigrationId = "watched-backfill-v1";
    private const int WatchedPercentageThreshold = 95;

    private sealed record EpisodePosition(string Id, int Season, int Number);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            using var scope = _scopeFactory.CreateScope();
            var migrationRepository = scope.ServiceProvider.GetRequiredService<IMigrationRepository>();

            if (!await TryAcquireLockAsync(migrationRepository))
            {
                _logger.LogInformation("Backfill de assistidos ja executado ou em execucao em outra instancia");
                return;
            }

            await RunBackfillAsync(scope.ServiceProvider, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Encerramento da aplicação
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha no backfill de assistidos");
        }
    }

    private static async Task<bool> TryAcquireLockAsync(IMigrationRepository migrationRepository)
    {
        try
        {
            await migrationRepository.CreateAsync(new MigrationEntity { Id = MigrationId });
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    private async Task RunBackfillAsync(IServiceProvider services, CancellationToken stoppingToken)
    {
        var progressRepository = services.GetRequiredService<ISiteWatchProgressRepository>();
        var watchedRepository = services.GetRequiredService<ISiteWatchedRepository>();
        var seriesRepository = services.GetRequiredService<ISeriesRepository>();

        var progressList = await progressRepository.GetAllAsync();
        var episodesBySeriesId = new Dictionary<string, List<EpisodePosition>?>();
        int processed = 0, failed = 0, skipped = 0;

        foreach (var progress in progressList)
        {
            stoppingToken.ThrowIfCancellationRequested();

            try
            {
                var items = await BuildItemsAsync(progress, seriesRepository, episodesBySeriesId);

                if (items.Count == 0)
                {
                    skipped++;
                    continue;
                }

                await watchedRepository.MarkAsync(progress.SiteUserId, progress.ContentId, progress.Type, items);
                processed++;
            }
            catch (Exception ex)
            {
                failed++;
                _logger.LogWarning(ex, "Falha no backfill de um progresso de assistido");
            }
        }

        _logger.LogInformation(
            "Backfill de assistidos concluido: {Total} progressos, {Processed} marcados, {Skipped} ignorados, {Failed} falhas",
            progressList.Count, processed, skipped, failed);
    }

    private static async Task<List<(string? EpisodeId, int? Season)>> BuildItemsAsync(
        WatchProgressEntity progress,
        ISeriesRepository seriesRepository,
        Dictionary<string, List<EpisodePosition>?> episodesBySeriesId)
    {
        var items = new List<(string? EpisodeId, int? Season)>();
        var isCompleted = progress.ProgressPercentage >= WatchedPercentageThreshold;

        if (progress.Type == "movie")
        {
            if (isCompleted)
                items.Add((null, null));

            return items;
        }

        if (progress.Type != "series")
            return items;

        if (!episodesBySeriesId.TryGetValue(progress.ContentId, out var orderedEpisodes))
        {
            orderedEpisodes = await LoadOrderedEpisodesAsync(progress.ContentId, seriesRepository);
            episodesBySeriesId[progress.ContentId] = orderedEpisodes;
        }

        if (orderedEpisodes is null)
            return items;

        var currentIndex = string.IsNullOrEmpty(progress.EpisodeId)
            ? -1
            : orderedEpisodes.FindIndex(e => e.Id == progress.EpisodeId);

        // Fallback pela temporada e número do episódio
        if (currentIndex < 0)
            currentIndex = orderedEpisodes.FindIndex(e => e.Season == progress.Season && e.Number == progress.EpisodeNumber);

        if (currentIndex < 0)
            return items;

        var lastIndexToMark = isCompleted ? currentIndex : currentIndex - 1;

        items.AddRange(orderedEpisodes
            .Take(lastIndexToMark + 1)
            .Select(e => ((string?)e.Id, (int?)e.Season)));

        return items;
    }

    private static async Task<List<EpisodePosition>?> LoadOrderedEpisodesAsync(string seriesId, ISeriesRepository seriesRepository)
    {
        var series = await seriesRepository.GetWithEpisodesAsync(seriesId);

        if (series is null)
            return null;

        // OrderBy é estável: empates mantêm a ordem original da lista
        return series.Episodes
            .Where(e => !e.Disabled)
            .OrderBy(e => e.Season)
            .ThenBy(e => e.Number > 0 ? e.Number : int.MaxValue)
            .Select(e => new EpisodePosition(e.Id, e.Season, e.Number))
            .ToList();
    }
}
