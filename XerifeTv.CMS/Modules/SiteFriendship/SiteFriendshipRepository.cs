using Microsoft.Extensions.Options;
using MongoDB.Driver;
using XerifeTv.CMS.Modules.Abstractions.Repositories;
using XerifeTv.CMS.Shared.Database.MongoDB;

namespace XerifeTv.CMS.Modules.SiteFriendship;

public interface ISiteFriendshipRepository
{
    Task<SiteFriendshipEntity?> GetPairAsync(string userA, string userB);
    Task<List<SiteFriendshipEntity>> GetForUserAsync(string userId);
    Task AddAsync(SiteFriendshipEntity entity);
    Task<bool> AcceptAsync(string requesterId, string addresseeId);
    Task<bool> DeletePairAsync(string userA, string userB, string status);
}

public sealed class SiteFriendshipRepository(IOptions<DBSettings> options)
    : BaseRepository<SiteFriendshipEntity>(ECollection.SITE_FRIENDSHIPS, options), ISiteFriendshipRepository
{
    public async Task<SiteFriendshipEntity?> GetPairAsync(string userA, string userB)
    {
        var id = SiteFriendshipEntity.PairId(userA, userB);
        return await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public Task<List<SiteFriendshipEntity>> GetForUserAsync(string userId)
        => _collection.Find(x => x.RequesterId == userId || x.AddresseeId == userId)
            .SortByDescending(x => x.CreateAt).ToListAsync();

    public async Task AddAsync(SiteFriendshipEntity entity)
    {
        entity.Id = SiteFriendshipEntity.PairId(entity.RequesterId, entity.AddresseeId);
        try
        {
            await _collection.InsertOneAsync(entity);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
        }
    }

    public async Task<bool> AcceptAsync(string requesterId, string addresseeId)
    {
        var filter = Builders<SiteFriendshipEntity>.Filter.Eq(x => x.Id, SiteFriendshipEntity.PairId(requesterId, addresseeId))
            & Builders<SiteFriendshipEntity>.Filter.Eq(x => x.RequesterId, requesterId)
            & Builders<SiteFriendshipEntity>.Filter.Eq(x => x.Status, SiteFriendshipEntity.Pending);
        var now = DateTime.UtcNow;
        var result = await _collection.UpdateOneAsync(filter, Builders<SiteFriendshipEntity>.Update
            .Set(x => x.Status, SiteFriendshipEntity.Accepted).Set(x => x.AcceptedAt, now).Set(x => x.UpdateAt, now));
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeletePairAsync(string userA, string userB, string status)
    {
        var id = SiteFriendshipEntity.PairId(userA, userB);
        var result = await _collection.DeleteOneAsync(x => x.Id == id && x.Status == status);
        return result.DeletedCount > 0;
    }
}
