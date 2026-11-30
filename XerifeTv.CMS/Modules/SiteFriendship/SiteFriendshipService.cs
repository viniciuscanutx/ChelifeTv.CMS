using XerifeTv.CMS.Modules.SiteBadge;
using XerifeTv.CMS.Modules.SiteUser;
using XerifeTv.CMS.Modules.SiteUser.Interfaces;

namespace XerifeTv.CMS.Modules.SiteFriendship;

public interface ISiteFriendshipService
{
    Task<FriendsResponse> GetAsync(string userId);
    Task<IReadOnlyList<FriendSearchResult>> SearchAsync(string userId, string term);
    Task RequestAsync(string userId, string targetId);
    Task AcceptAsync(string userId, string requesterId);
    Task DeleteRequestAsync(string userId, string otherId);
    Task RemoveFriendAsync(string userId, string friendId);
    Task<bool> AreFriendsAsync(string userA, string userB);
    Task<IReadOnlyList<string>> GetFriendIdsAsync(string userId);
}

public sealed class SiteFriendshipService(ISiteFriendshipRepository friendships, ISiteUserRepository users,
    ISiteBadgeService badges) : ISiteFriendshipService
{
    private const int MinSearchLength = 2;
    private const int SearchLimit = 10;

    public async Task<FriendsResponse> GetAsync(string userId)
    {
        var links = await friendships.GetForUserAsync(userId);
        var people = await LoadUsersAsync(links.Select(x => x.OtherUserId(userId)));

        List<FriendResponse> ToResponses(IEnumerable<SiteFriendshipEntity> items, Func<SiteFriendshipEntity, DateTime> since)
            => items.Where(x => people.ContainsKey(x.OtherUserId(userId)))
                .Select(x => ToFriend(people[x.OtherUserId(userId)], since(x))).ToList();

        var accepted = links.Where(x => x.Status == SiteFriendshipEntity.Accepted);
        var pending = links.Where(x => x.Status == SiteFriendshipEntity.Pending).ToList();
        return new FriendsResponse(
            ToResponses(accepted, x => x.AcceptedAt ?? x.CreateAt).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            ToResponses(pending.Where(x => x.AddresseeId == userId), x => x.CreateAt),
            ToResponses(pending.Where(x => x.RequesterId == userId), x => x.CreateAt));
    }

    public async Task<IReadOnlyList<FriendSearchResult>> SearchAsync(string userId, string term)
    {
        var cleanTerm = term?.Trim() ?? string.Empty;
        if (cleanTerm.Length < MinSearchLength)
            throw new ArgumentException($"Digite pelo menos {MinSearchLength} letras.");

        var found = (await users.SearchByNameAsync(cleanTerm, userId, SearchLimit)).ToList();
        var links = (await friendships.GetForUserAsync(userId)).ToDictionary(x => x.OtherUserId(userId));
        var selected = await LoadSelectedBadgesAsync(found);

        return found.Select(user => new FriendSearchResult(user.Id, user.Name, user.AvatarUrl, user.AvatarGiphyId,
            SelectedBadge(user, selected), Relation(userId, links.GetValueOrDefault(user.Id)))).ToList();
    }

    public async Task RequestAsync(string userId, string targetId)
    {
        if (string.IsNullOrWhiteSpace(targetId) || targetId == userId)
            throw new ArgumentException("Escolha outra pessoa.");
        if (await users.GetAsync(targetId) is null)
            throw new KeyNotFoundException("Usuário não encontrado.");

        var existing = await friendships.GetPairAsync(userId, targetId);
        if (existing is null)
        {
            await friendships.AddAsync(new SiteFriendshipEntity { RequesterId = userId, AddresseeId = targetId });
            return;
        }
        // Pedir para quem já te pediu aceita o pedido
        if (existing.Status == SiteFriendshipEntity.Pending && existing.RequesterId == targetId)
            await friendships.AcceptAsync(targetId, userId);
    }

    public async Task AcceptAsync(string userId, string requesterId)
    {
        if (!await friendships.AcceptAsync(requesterId, userId))
            throw new KeyNotFoundException("Pedido de amizade não encontrado.");
    }

    public async Task DeleteRequestAsync(string userId, string otherId)
    {
        if (!await friendships.DeletePairAsync(userId, otherId, SiteFriendshipEntity.Pending))
            throw new KeyNotFoundException("Pedido de amizade não encontrado.");
    }

    public async Task RemoveFriendAsync(string userId, string friendId)
    {
        if (!await friendships.DeletePairAsync(userId, friendId, SiteFriendshipEntity.Accepted))
            throw new KeyNotFoundException("Amizade não encontrada.");
    }

    public async Task<bool> AreFriendsAsync(string userA, string userB)
        => await friendships.GetPairAsync(userA, userB) is { Status: SiteFriendshipEntity.Accepted };

    public async Task<IReadOnlyList<string>> GetFriendIdsAsync(string userId)
        => (await friendships.GetForUserAsync(userId))
            .Where(x => x.Status == SiteFriendshipEntity.Accepted)
            .Select(x => x.OtherUserId(userId))
            .ToList();

    private static string Relation(string userId, SiteFriendshipEntity? link) => link switch
    {
        null => "none",
        { Status: SiteFriendshipEntity.Accepted } => "friend",
        _ when link.AddresseeId == userId => "incoming",
        _ => "outgoing",
    };

    private async Task<Dictionary<string, (SiteUserEntity User, SiteBadgeResponse? Badge)>> LoadUsersAsync(IEnumerable<string> ids)
    {
        var found = (await users.GetByIdsAsync(ids.Distinct())).ToList();
        var selected = await LoadSelectedBadgesAsync(found);
        return found.ToDictionary(x => x.Id, x => (x, SelectedBadge(x, selected)));
    }

    private async Task<Dictionary<string, SiteBadgeResponse>> LoadSelectedBadgesAsync(IEnumerable<SiteUserEntity> people)
    {
        var ids = people.Select(x => x.SelectedBadgeId).OfType<string>().Distinct().ToList();
        if (ids.Count == 0) return new();
        return (await badges.GetAssignedAsync(ids)).ToDictionary(x => x.Id);
    }

    private static SiteBadgeResponse? SelectedBadge(SiteUserEntity user, Dictionary<string, SiteBadgeResponse> badges)
        => user.SelectedBadgeId is { } id ? badges.GetValueOrDefault(id) : null;

    private static FriendResponse ToFriend((SiteUserEntity User, SiteBadgeResponse? Badge) person, DateTime since)
        => new(person.User.Id, person.User.Name, person.User.AvatarUrl, person.User.AvatarGiphyId, person.Badge, since);
}
