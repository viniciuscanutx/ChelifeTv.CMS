using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.SiteWatched.Dtos.Request;
using XerifeTv.CMS.Modules.SiteWatched.Dtos.Response;
using XerifeTv.CMS.Modules.SiteWatched.Interfaces;

namespace XerifeTv.CMS.Modules.SiteWatched;

public sealed class SiteWatchedService(
    ISiteWatchedRepository _repository) : ISiteWatchedService
{
    private const string MovieType = "movie";
    private const string SeriesType = "series";

    public async Task<Result<WatchedStateResponseDto>> GetAsync(string siteUserId, string contentId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(contentId))
                return Result<WatchedStateResponseDto>.Failure(new Error("400", "ContentId obrigatorio"));

            return Result<WatchedStateResponseDto>.Success(await GetStateAsync(siteUserId, contentId));
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<WatchedStateResponseDto>.Failure(error);
        }
    }

    public async Task<Result<WatchedStateResponseDto>> MarkAsync(string siteUserId, MarkWatchedRequestDto dto)
    {
        try
        {
            var validationError = Validate(dto, out var episodeIds);
            if (validationError is not null)
                return Result<WatchedStateResponseDto>.Failure(validationError);

            var items = new List<(string? EpisodeId, int? Season)>();

            if (dto.Type == MovieType)
                items.Add((null, null));
            else
                items.AddRange(episodeIds.Select(id => ((string?)id, dto.Season)));

            await _repository.MarkAsync(siteUserId, dto.ContentId, dto.Type, items);

            return Result<WatchedStateResponseDto>.Success(await GetStateAsync(siteUserId, dto.ContentId));
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<WatchedStateResponseDto>.Failure(error);
        }
    }

    public async Task<Result<WatchedStateResponseDto>> UnmarkAsync(string siteUserId, MarkWatchedRequestDto dto)
    {
        try
        {
            var validationError = Validate(dto, out var episodeIds);
            if (validationError is not null)
                return Result<WatchedStateResponseDto>.Failure(validationError);

            var idsToRemove = new List<string?>();

            if (dto.Type == MovieType)
                idsToRemove.Add(null);
            else
                idsToRemove.AddRange(episodeIds);

            await _repository.UnmarkAsync(siteUserId, dto.ContentId, idsToRemove);

            return Result<WatchedStateResponseDto>.Success(await GetStateAsync(siteUserId, dto.ContentId));
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<WatchedStateResponseDto>.Failure(error);
        }
    }

    private async Task<WatchedStateResponseDto> GetStateAsync(string siteUserId, string contentId)
    {
        var records = await _repository.GetByContentAsync(siteUserId, contentId);

        var isWatched = records.Any(r => r.EpisodeId is null);
        var episodeIds = records
            .Where(r => r.EpisodeId is not null)
            .Select(r => r.EpisodeId!)
            .ToList();

        return new WatchedStateResponseDto(isWatched, episodeIds);
    }

    private static Error? Validate(MarkWatchedRequestDto dto, out List<string> episodeIds)
    {
        episodeIds = [];

        if (string.IsNullOrWhiteSpace(dto.ContentId))
            return new Error("400", "ContentId obrigatorio");

        if (dto.Type != MovieType && dto.Type != SeriesType)
            return new Error("400", "Type invalido");

        if (dto.Type == SeriesType)
        {
            episodeIds = (dto.EpisodeIds ?? [])
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            if (episodeIds.Count == 0)
                return new Error("400", "EpisodeIds obrigatorio para series");
        }

        return null;
    }
}
