using Microsoft.AspNetCore.SignalR;
using XerifeTv.CMS.Modules.SiteFriendship;

namespace XerifeTv.CMS.Modules.WatchParty;

// Singleton com o IHubContext: avisa a sala e fecha fora do ciclo de vida do hub (que é por chamada)
public sealed class WatchPartyLifecycle(WatchPartyRoomStore store, WatchPartyPresence presence,
    IHubContext<WatchPartyHub> hub, IServiceScopeFactory scopeFactory, ILogger<WatchPartyLifecycle> logger)
{
    public static readonly TimeSpan OfflineTolerance = TimeSpan.FromSeconds(60);

    public static string GroupName(string roomId) => $"party:{roomId}";

    public Task NotifyMembersAsync(WatchPartyRoom room)
        => hub.Clients.Group(GroupName(room.Id)).SendAsync("MembersChanged", room.MembersResponse());

    public FriendPresenceResponse PresenceOf(string userId)
    {
        var room = store.GetRoomOf(userId);
        var activity = room is null ? null : new FriendActivityResponse(room.Id, room.Title, room.ContentType, room.ContentId);
        return new FriendPresenceResponse(userId, presence.IsOnline(userId), activity);
    }

    // Avisa os amigos de cada pessoa que ela ficou online/offline ou entrou/saiu de uma sala
    public async Task NotifyPresenceAsync(IEnumerable<string> userIds)
    {
        using var scope = scopeFactory.CreateScope();
        var friendships = scope.ServiceProvider.GetRequiredService<ISiteFriendshipService>();
        foreach (var userId in userIds.Distinct())
        {
            var friendIds = await friendships.GetFriendIdsAsync(userId);
            if (friendIds.Count > 0)
                await hub.Clients.Users(friendIds).SendAsync("PresenceChanged", PresenceOf(userId));
        }
    }

    public async Task CloseAsync(WatchPartyRoom room, string reason)
    {
        var connections = room.ConnectionIds();
        var memberIds = room.MemberIds();
        if (!store.Remove(room)) return;
        await hub.Clients.Group(GroupName(room.Id)).SendAsync("RoomClosed", new { reason });
        foreach (var connectionId in connections)
            await hub.Groups.RemoveFromGroupAsync(connectionId, GroupName(room.Id));
        await NotifyPresenceAsync(memberIds);
    }

    public async Task RemoveMemberAsync(WatchPartyRoom room, string userId)
    {
        var connections = room.RemoveMember(userId);
        store.Unassign(userId, room.Id);
        foreach (var connectionId in connections)
            await hub.Groups.RemoveFromGroupAsync(connectionId, GroupName(room.Id));
        await NotifyMembersAsync(room);
        await NotifyPresenceAsync([userId]);
    }

    // Quem caiu tem 60 s para voltar; anfitrião que não volta encerra a sala
    public void ScheduleOfflineCheck(string roomId, string userId)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(OfflineTolerance);
                var room = store.Get(roomId);
                if (room is null || !room.HasMember(userId) || room.IsOnline(userId)) return;
                if (room.IsHost(userId)) await CloseAsync(room, "O anfitrião saiu da sala.");
                else await RemoveMemberAsync(room, userId);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falha ao conferir conexão na sala {RoomId}", roomId);
            }
        });
    }
}
