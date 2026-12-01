using Microsoft.Extensions.Options;
using MongoDB.Driver;
using XerifeTv.CMS.Modules.Abstractions.Repositories;
using XerifeTv.CMS.Modules.SiteWatched.Interfaces;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Modules.SiteWatched;

public sealed class SiteWatchedRepository(IOptions<DBSettings> options)
    : BaseRepository<WatchedEntity>(ECollection.SITE_WATCHED, options), ISiteWatchedRepository
{
    private static bool _isIndexEnsured;

    public async Task<List<WatchedEntity>> GetByContentAsync(string siteUserId, string contentId)
    {
        return await _collection
            .Find(r => r.SiteUserId == siteUserId && r.ContentId == contentId)
            .ToListAsync();
    }

    public async Task MarkAsync(string siteUserId, string contentId, string type, IEnumerable<(string? EpisodeId, int? Season)> items)
    {
        await EnsureIndexAsync();

        var now = DateTime.UtcNow;
        var filterBuilder = Builders<WatchedEntity>.Filter;

        var writes = items
            .Select(item => new UpdateOneModel<WatchedEntity>(
                filterBuilder.Eq(r => r.SiteUserId, siteUserId)
                    & filterBuilder.Eq(r => r.ContentId, contentId)
                    & filterBuilder.Eq(r => r.EpisodeId, item.EpisodeId),
                Builders<WatchedEntity>.Update
                    .SetOnInsert(r => r.Id, Guid.NewGuid().ToString())
                    .SetOnInsert(r => r.CreateAt, now)
                    .SetOnInsert(r => r.SiteUserId, siteUserId)
                    .SetOnInsert(r => r.ContentId, contentId)
                    .SetOnInsert(r => r.Type, type)
                    .SetOnInsert(r => r.EpisodeId, item.EpisodeId)
                    .SetOnInsert(r => r.Season, item.Season))
            {
                IsUpsert = true
            })
            .ToList();

        if (writes.Count == 0)
            return;

        if (writes.Count == 1)
        {
            await _collection.UpdateOneAsync(writes[0].Filter, writes[0].Update, new UpdateOptions { IsUpsert = true });
            return;
        }

        await _collection.BulkWriteAsync(writes, new BulkWriteOptions { IsOrdered = false });
    }

    public async Task UnmarkAsync(string siteUserId, string contentId, IEnumerable<string?> episodeIds)
    {
        var ids = episodeIds.ToList();

        if (ids.Count == 0)
            return;

        var filterBuilder = Builders<WatchedEntity>.Filter;
        var filter = filterBuilder.Eq(r => r.SiteUserId, siteUserId)
            & filterBuilder.Eq(r => r.ContentId, contentId)
            & filterBuilder.In(r => r.EpisodeId, ids);

        await _collection.DeleteManyAsync(filter);
    }

    // Cria o índice único uma vez por processo (idempotente no Mongo)
    private async Task EnsureIndexAsync()
    {
        if (_isIndexEnsured)
            return;

        var keys = Builders<WatchedEntity>.IndexKeys
            .Ascending(r => r.SiteUserId)
            .Ascending(r => r.ContentId)
            .Ascending(r => r.EpisodeId);

        await _collection.Indexes.CreateOneAsync(
            new CreateIndexModel<WatchedEntity>(keys, new CreateIndexOptions { Unique = true }));

        _isIndexEnsured = true;
    }
}
