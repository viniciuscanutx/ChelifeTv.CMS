using System.ComponentModel.DataAnnotations;
using XerifeTv.CMS.Modules.SiteBadge;

namespace XerifeTv.CMS.Modules.SiteFriendship;

public record FriendRequestRequest([Required, StringLength(100)] string UserId);

public record FriendResponse(string Id, string Name, string? AvatarUrl, string? AvatarGiphyId,
    SiteBadgeResponse? SelectedBadge, DateTime Since);

public record FriendsResponse(IReadOnlyList<FriendResponse> Friends, IReadOnlyList<FriendResponse> Incoming,
    IReadOnlyList<FriendResponse> Outgoing);

// relation: none | friend | incoming | outgoing
public record FriendSearchResult(string Id, string Name, string? AvatarUrl, string? AvatarGiphyId,
    SiteBadgeResponse? SelectedBadge, string Relation);
