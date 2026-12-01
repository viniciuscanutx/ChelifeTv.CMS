using XerifeTv.CMS.Modules.Abstractions.Interfaces;
using XerifeTv.CMS.Modules.Abstractions.ValueObjects;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Common.Dtos;
using XerifeTv.CMS.Modules.Series.Dtos.Request;

namespace XerifeTv.CMS.Modules.Series.Interfaces;

public interface ISeriesRepository : IBaseRepository<SeriesEntity>
{
    Task<PagedList<SeriesEntity>> GetByFilterAsync(GetSeriesByFilterRequestDto dto);
    Task<IEnumerable<ItemsByCategory<SeriesEntity>>> GetGroupByCategoryAsync(GetGroupByCategoryRequestDto dto);
    Task<SeriesEntity?> GetEpisodesBySeasonAsync(string serieId, int season, bool includeDisabled, int? especificEpisode = null);
    Task<SeriesEntity?> GetWithEpisodesAsync(string id);
    Task<string> CreateEpisodeAsync(string serieId, Episode episode);
    Task UpdateEpisodeAsync(string serieId, Episode episode);
    Task<bool> DeleteEpisodeAsync(string serieId, string episodeId);
    Task<SeriesEntity?> GetByImdbIdAsync(string imdbId);
    Task<ICollection<CategoryCountDto>> GetCategoriesWithCountAsync(bool includeDisabled = true);
    Task<IReadOnlyList<SeriesEntity>> GetLatestEnabledAsync(int limit);
    Task<ICollection<SeriesEntity>> GetSeriesRecommendedBySeriesIdAsync(string seriesId, int limit);
    Task<IEnumerable<SeriesEntity>> GetSeriesByFranchiseIdAsync(string franchiseId, int limit, string? seriesIdIgnore = null);
    Task<long> CountByFranchiseIdAsync(string franchiseId);
    Task<IReadOnlyList<SeriesEntity>> GetWithEpisodesByVideoHostAsync(string host);
    Task UpdateEpisodesVideoUrlsAsync(string seriesId, IEnumerable<(string EpisodeId, Video? Video, string? AlternativeVideoUrl)> episodes);
    Task<IReadOnlyList<SeriesEntity>> GetEnabledByTmdbIdsOrTitlesAsync(IReadOnlyCollection<string> tmdbIds, IReadOnlyCollection<string> titles);
    Task UpdateCreditsAsync(string seriesId, ICollection<CastMember> cast, ICollection<CrewMember> crew, string? tmdbId);
}
