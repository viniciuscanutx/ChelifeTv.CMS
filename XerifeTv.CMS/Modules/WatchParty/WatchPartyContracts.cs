namespace XerifeTv.CMS.Modules.WatchParty;

// Mensagens do hub: o SignalR não valida DataAnnotations, a validação fica no WatchPartyRoom
public record CreateWatchPartyRequest(string ContentType, string ContentId, string Title, string? Poster = null,
    int? Season = null, string? EpisodeId = null, string Audio = "dub");

public record WatchPartyMemberResponse(string Id, string Name, string? AvatarUrl, string? AvatarGiphyId, bool IsHost,
    bool Ready, bool Online);

public record WatchPartyPlaybackResponse(string State, double Position, DateTime UpdatedAtUtc);

public record WatchPartyRoomResponse(string Id, string HostId, string ContentType, string ContentId, string Title,
    string? Poster, int? Season, string? EpisodeId, string Audio, WatchPartyPlaybackResponse Playback,
    IReadOnlyList<WatchPartyMemberResponse> Members, IReadOnlyList<WatchPartyChatMessageResponse> Chat,
    DateTime ServerTimeUtc);

public record WatchPartyChatMessageResponse(string Id, string UserId, string Name, string? AvatarUrl,
    string? AvatarGiphyId, string Text, DateTime SentAtUtc);

public record WatchPartyInviteResponse(string RoomId, string HostId, string HostName, string? HostAvatarUrl,
    string? HostAvatarGiphyId, string ContentType, string ContentId, string Title, string? Poster);
