using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using XerifeTv.CMS.Modules.SiteFriendship;
using XerifeTv.CMS.Modules.SiteUser.Interfaces;

namespace XerifeTv.CMS.Modules.WatchParty;

[Authorize(AuthenticationSchemes = "SiteJwt")]
public sealed class WatchPartyHub(WatchPartyRoomStore store, WatchPartyLifecycle lifecycle, WatchPartyPresence presence,
    ISiteFriendshipService friendships, ISiteUserRepository users) : Hub
{
    private string UserId => Context.UserIdentifier ?? throw new HubException("Sessão expirada. Entre de novo.");

    public override async Task OnConnectedAsync()
    {
        if (Context.UserIdentifier is { } userId && presence.Connect(userId))
            await NotifyFriendsPresenceAsync(userId, true);
        await base.OnConnectedAsync();
    }

    // Amigos com o site aberto agora (o resto chega por PresenceChanged)
    public async Task<IReadOnlyList<string>> GetOnlineFriends()
        => (await friendships.GetFriendIdsAsync(UserId)).Where(presence.IsOnline).ToList();

    public async Task<WatchPartyRoomResponse> CreateRoom(CreateWatchPartyRequest request)
    {
        var profile = await LoadProfileAsync();
        await LeaveRoom();
        WatchPartyRoom room;
        try
        {
            room = store.Create(UserId, request);
        }
        catch (ArgumentException exception)
        {
            throw new HubException(exception.Message);
        }
        await AttachAsync(room, profile);
        return room.ToResponse();
    }

    public async Task<WatchPartyRoomResponse> JoinRoom(string roomId)
    {
        var room = store.Get(roomId) ?? throw new HubException("Essa sala não existe mais.");
        if (!room.IsHost(UserId) && !await friendships.AreFriendsAsync(room.HostId, UserId))
        {
            var hostName = room.GetMember(room.HostId)?.Name ?? "quem criou a sala";
            throw new HubException($"Você precisa ser amigo de {hostName} para entrar.");
        }

        if (store.GetRoomOf(UserId) is { } current && current.Id != room.Id) await LeaveRoom();
        await AttachAsync(room, await LoadProfileAsync());
        await lifecycle.NotifyMembersAsync(room);
        return room.ToResponse();
    }

    public async Task LeaveRoom()
    {
        if (store.GetRoomOf(UserId) is not { } room) return;
        if (room.IsHost(UserId)) await lifecycle.CloseAsync(room, "O anfitrião encerrou a sala.");
        else await lifecycle.RemoveMemberAsync(room, UserId);
    }

    public async Task Invite(string friendId)
    {
        var room = store.GetRoomOf(UserId);
        if (room is null || !room.IsHost(UserId)) throw new HubException("Só quem criou a sala pode convidar.");
        if (!await friendships.AreFriendsAsync(UserId, friendId)) throw new HubException("Só dá para convidar amigos.");

        var host = room.GetMember(UserId)!;
        await Clients.User(friendId).SendAsync("InviteReceived", new WatchPartyInviteResponse(room.Id, host.Id, host.Name,
            host.AvatarUrl, host.AvatarGiphyId, room.ContentType, room.ContentId, room.Title, room.Poster));
    }

    // Play/pause/seek e o pulso de posição do anfitrião (a cada 5 s tocando)
    public async Task UpdatePlayback(string state, double position)
    {
        var room = RequireHostRoom();
        WatchPartyPlaybackResponse playback;
        try
        {
            playback = room.SetPlayback(state, position);
        }
        catch (ArgumentException exception)
        {
            throw new HubException(exception.Message);
        }
        await Clients.OthersInGroup(WatchPartyLifecycle.GroupName(room.Id)).SendAsync("PlaybackChanged", playback);
    }

    // Troca de episódio ou de áudio; a sala volta pausada até o anfitrião dar play
    public async Task<WatchPartyRoomResponse> ChangeMedia(int? season, string? episodeId, string audio)
    {
        var room = RequireHostRoom();
        try
        {
            room.ChangeMedia(season, episodeId, audio);
        }
        catch (ArgumentException exception)
        {
            throw new HubException(exception.Message);
        }
        var snapshot = room.ToResponse();
        await Clients.OthersInGroup(WatchPartyLifecycle.GroupName(room.Id)).SendAsync("MediaChanged", snapshot);
        return snapshot;
    }

    public async Task SendChat(string text)
    {
        var room = store.GetRoomOf(UserId) ?? throw new HubException("Você não está numa sala.");
        WatchPartyChatMessageResponse message;
        try
        {
            message = room.AddChatMessage(UserId, text);
        }
        catch (ArgumentException exception)
        {
            throw new HubException(exception.Message);
        }
        await Clients.Group(WatchPartyLifecycle.GroupName(room.Id)).SendAsync("ChatMessage", message);
    }

    private WatchPartyRoom RequireHostRoom()
    {
        var room = store.GetRoomOf(UserId);
        if (room is null || !room.IsHost(UserId)) throw new HubException("Só quem criou a sala controla o vídeo.");
        return room;
    }

    public async Task SetReady(bool ready)
    {
        var room = store.GetRoomOf(UserId) ?? throw new HubException("Você não está numa sala.");
        room.SetReady(UserId, ready);
        await lifecycle.NotifyMembersAsync(room);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (userId is not null && store.GetRoomOf(userId) is { } room && room.Disconnect(userId, Context.ConnectionId))
        {
            lifecycle.ScheduleOfflineCheck(room.Id, userId);
            await lifecycle.NotifyMembersAsync(room);
        }
        if (userId is not null && presence.Disconnect(userId))
            await NotifyFriendsPresenceAsync(userId, false);
        await base.OnDisconnectedAsync(exception);
    }

    private async Task NotifyFriendsPresenceAsync(string userId, bool online)
    {
        var friendIds = await friendships.GetFriendIdsAsync(userId);
        if (friendIds.Count > 0)
            await Clients.Users(friendIds).SendAsync("PresenceChanged", new { userId, online });
    }

    private async Task AttachAsync(WatchPartyRoom room, WatchPartyMember profile)
    {
        room.Connect(profile, Context.ConnectionId);
        store.Assign(UserId, room.Id);
        await Groups.AddToGroupAsync(Context.ConnectionId, WatchPartyLifecycle.GroupName(room.Id));
    }

    private async Task<WatchPartyMember> LoadProfileAsync()
    {
        var user = await users.GetAsync(UserId) ?? throw new HubException("Conta não encontrada.");
        return new WatchPartyMember(user.Id, user.Name, user.AvatarUrl, user.AvatarGiphyId);
    }
}
