using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Integrations.IntroDb.Dtos;

namespace XerifeTv.CMS.Modules.Integrations.IntroDb.Services;

public interface IIntroDbService
{
    Task<Result<GetEpisodeSegmentsResponseDto>> GetEpisodeSegmentsAsync(
        string? tmdbId, string? imdbId, int season, int episodeNumber, int durationSeconds);
}
