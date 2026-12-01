using XerifeTv.CMS.Modules.Abstractions.Interfaces;

namespace XerifeTv.CMS.Modules.SiteWatched.Interfaces;

public interface ISiteWatchedRepository : IBaseRepository<WatchedEntity>
{
    Task<List<WatchedEntity>> GetByContentAsync(string siteUserId, string contentId);
    Task MarkAsync(string siteUserId, string contentId, string type, IEnumerable<(string? EpisodeId, int? Season)> items);
    Task UnmarkAsync(string siteUserId, string contentId, IEnumerable<string?> episodeIds);
}
