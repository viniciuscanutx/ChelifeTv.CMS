using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace XerifeTv.CMS.Modules.WatchParty;

// Singleton: a VPS roda uma instância só, então as salas ficam na memória
public sealed class WatchPartyRoomStore
{
    private const string IdAlphabet = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int IdLength = 8;

    private readonly ConcurrentDictionary<string, WatchPartyRoom> _rooms = new();
    private readonly ConcurrentDictionary<string, string> _roomByUser = new();

    public WatchPartyRoom Create(string hostId, CreateWatchPartyRequest content)
    {
        while (true)
        {
            var room = new WatchPartyRoom(RandomNumberGenerator.GetString(IdAlphabet, IdLength), hostId, content);
            if (_rooms.TryAdd(room.Id, room)) return room;
        }
    }

    public WatchPartyRoom? Get(string roomId)
        => string.IsNullOrWhiteSpace(roomId) ? null : _rooms.GetValueOrDefault(roomId);

    public WatchPartyRoom? GetRoomOf(string userId)
        => _roomByUser.TryGetValue(userId, out var roomId) ? Get(roomId) : null;

    public void Assign(string userId, string roomId) => _roomByUser[userId] = roomId;

    public void Unassign(string userId, string roomId)
        => _roomByUser.TryRemove(new KeyValuePair<string, string>(userId, roomId));

    public bool Remove(WatchPartyRoom room)
    {
        if (!_rooms.TryRemove(room.Id, out _)) return false;
        foreach (var userId in room.MemberIds()) Unassign(userId, room.Id);
        return true;
    }
}
