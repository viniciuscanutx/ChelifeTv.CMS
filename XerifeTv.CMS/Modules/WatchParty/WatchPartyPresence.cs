using System.Collections.Concurrent;

namespace XerifeTv.CMS.Modules.WatchParty;

// Quem está com o site aberto agora (conexões abertas no hub); várias abas contam como uma pessoa
public sealed class WatchPartyPresence
{
    private readonly ConcurrentDictionary<string, int> _connections = new();

    // Devolve true quando a pessoa acabou de ficar online
    public bool Connect(string userId)
        => _connections.AddOrUpdate(userId, 1, (_, count) => count + 1) == 1;

    // Devolve true quando a pessoa acabou de ficar offline
    public bool Disconnect(string userId)
    {
        var remaining = _connections.AddOrUpdate(userId, 0, (_, count) => Math.Max(0, count - 1));
        if (remaining > 0) return false;
        _connections.TryRemove(new KeyValuePair<string, int>(userId, 0));
        return true;
    }

    public bool IsOnline(string userId) => _connections.TryGetValue(userId, out var count) && count > 0;
}
