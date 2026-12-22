using Microsoft.Extensions.Options;
using MongoDB.Driver;
using XerifeTv.CMS.Modules.Abstractions.Repositories;
using XerifeTv.CMS.Modules.EpisodeIntro.Interfaces;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Modules.EpisodeIntro;

public sealed class EpisodeIntroRepository(IOptions<DBSettings> options)
    : BaseRepository<EpisodeIntroEntity>(ECollection.EPISODE_INTROS, options), IEpisodeIntroRepository
{
    public async Task UpsertAsync(EpisodeIntroEntity entity)
    {
        entity.UpdateAt = DateTime.UtcNow;
        await _collection.ReplaceOneAsync(r => r.Id == entity.Id, entity, new ReplaceOptions { IsUpsert = true });
    }
}
