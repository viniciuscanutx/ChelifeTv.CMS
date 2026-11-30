namespace XerifeTv.CMS.Modules.WatchParty;

public sealed class WatchPartyMember(string id, string name, string? avatarUrl, string? avatarGiphyId)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public string? AvatarUrl { get; } = avatarUrl;
    public string? AvatarGiphyId { get; } = avatarGiphyId;
    public HashSet<string> ConnectionIds { get; } = [];
    public bool Ready { get; set; }
    public DateTime JoinedAt { get; } = DateTime.UtcNow;
    public DateTime LastChatAtUtc { get; set; } = DateTime.MinValue;
}

// Sala só em memória: some quando o anfitrião sai ou o CMS reinicia
public sealed class WatchPartyRoom
{
    public const string Paused = "paused";
    public const string Playing = "playing";
    public const int MaxChatLength = 500;
    private const int ChatHistoryLimit = 50;
    private static readonly TimeSpan ChatCooldown = TimeSpan.FromMilliseconds(500);

    private readonly object _sync = new();
    private readonly Dictionary<string, WatchPartyMember> _members = [];
    private readonly Queue<WatchPartyChatMessageResponse> _chat = new();

    public WatchPartyRoom(string id, string hostId, CreateWatchPartyRequest content)
    {
        EnsureValidContent(content);
        Id = id;
        HostId = hostId;
        ContentType = content.ContentType;
        ContentId = content.ContentId;
        Title = content.Title;
        Poster = content.Poster;
        Season = content.Season;
        EpisodeId = content.EpisodeId;
        Audio = content.Audio;
    }

    public string Id { get; }
    public string HostId { get; }
    public string ContentType { get; }
    public string ContentId { get; }
    public string Title { get; }
    public string? Poster { get; }
    public int? Season { get; private set; }
    public string? EpisodeId { get; private set; }
    public string Audio { get; private set; }
    public string PlaybackState { get; private set; } = Paused;
    public double Position { get; private set; }
    public DateTime PlaybackUpdatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime CreatedAtUtc { get; } = DateTime.UtcNow;

    public bool IsHost(string userId) => userId == HostId;

    public void Connect(WatchPartyMember profile, string connectionId)
    {
        lock (_sync)
        {
            if (!_members.TryGetValue(profile.Id, out var member))
            {
                member = profile;
                _members[profile.Id] = member;
            }
            member.ConnectionIds.Add(connectionId);
        }
    }

    // Devolve true quando a pessoa ficou sem nenhuma conexão aberta
    public bool Disconnect(string userId, string connectionId)
    {
        lock (_sync)
        {
            if (!_members.TryGetValue(userId, out var member)) return false;
            member.ConnectionIds.Remove(connectionId);
            if (member.ConnectionIds.Count > 0) return false;
            member.Ready = false;
            return true;
        }
    }

    public IReadOnlyList<string> RemoveMember(string userId)
    {
        lock (_sync)
        {
            if (!_members.Remove(userId, out var member)) return [];
            return member.ConnectionIds.ToList();
        }
    }

    public bool HasMember(string userId)
    {
        lock (_sync) return _members.ContainsKey(userId);
    }

    public bool IsOnline(string userId)
    {
        lock (_sync) return _members.TryGetValue(userId, out var member) && member.ConnectionIds.Count > 0;
    }

    public void SetReady(string userId, bool ready)
    {
        lock (_sync)
        {
            if (_members.TryGetValue(userId, out var member)) member.Ready = ready;
        }
    }

    public WatchPartyMember? GetMember(string userId)
    {
        lock (_sync) return _members.GetValueOrDefault(userId);
    }

    public WatchPartyPlaybackResponse SetPlayback(string state, double position)
    {
        if (state is not (Paused or Playing)) throw new ArgumentException("Estado de reprodução inválido.");
        if (!double.IsFinite(position) || position < 0) throw new ArgumentException("Posição inválida.");
        lock (_sync)
        {
            PlaybackState = state;
            Position = position;
            PlaybackUpdatedAtUtc = DateTime.UtcNow;
            return CurrentPlayback();
        }
    }

    // Outro episódio ou áudio: volta pausado no início e todos precisam carregar de novo
    public void ChangeMedia(int? season, string? episodeId, string audio)
    {
        if (audio is not ("dub" or "sub")) throw new ArgumentException("Áudio inválido.");
        if (episodeId?.Length > 100) throw new ArgumentException("Episódio inválido.");
        lock (_sync)
        {
            Season = season;
            EpisodeId = episodeId;
            Audio = audio;
            PlaybackState = Paused;
            Position = 0;
            PlaybackUpdatedAtUtc = DateTime.UtcNow;
            foreach (var member in _members.Values) member.Ready = false;
        }
    }

    // Chat só em memória: guarda as últimas 50 para quem entra depois
    public WatchPartyChatMessageResponse AddChatMessage(string userId, string text)
    {
        var clean = text?.Trim() ?? string.Empty;
        if (clean.Length == 0) throw new ArgumentException("Escreva uma mensagem.");
        if (clean.Length > MaxChatLength) throw new ArgumentException($"A mensagem pode ter até {MaxChatLength} caracteres.");
        lock (_sync)
        {
            if (!_members.TryGetValue(userId, out var member)) throw new ArgumentException("Você não está nessa sala.");
            var now = DateTime.UtcNow;
            if (now - member.LastChatAtUtc < ChatCooldown) throw new ArgumentException("Calma, uma mensagem de cada vez.");
            member.LastChatAtUtc = now;
            var message = new WatchPartyChatMessageResponse(Guid.NewGuid().ToString("N"), member.Id, member.Name,
                member.AvatarUrl, member.AvatarGiphyId, clean, now);
            _chat.Enqueue(message);
            while (_chat.Count > ChatHistoryLimit) _chat.Dequeue();
            return message;
        }
    }

    public WatchPartyRoomResponse ToResponse()
    {
        lock (_sync)
        {
            var members = _members.Values
                .OrderByDescending(x => IsHost(x.Id)).ThenBy(x => x.JoinedAt)
                .Select(x => new WatchPartyMemberResponse(x.Id, x.Name, x.AvatarUrl, x.AvatarGiphyId, IsHost(x.Id),
                    x.Ready, x.ConnectionIds.Count > 0))
                .ToList();
            return new WatchPartyRoomResponse(Id, HostId, ContentType, ContentId, Title, Poster, Season, EpisodeId, Audio,
                CurrentPlayback(), members, _chat.ToList(), DateTime.UtcNow);
        }
    }

    // Posição de agora: tocando, soma o tempo desde o último comando
    private WatchPartyPlaybackResponse CurrentPlayback()
    {
        var now = DateTime.UtcNow;
        var position = PlaybackState == Playing ? Position + (now - PlaybackUpdatedAtUtc).TotalSeconds : Position;
        return new WatchPartyPlaybackResponse(PlaybackState, position, now);
    }

    public IReadOnlyList<WatchPartyMemberResponse> MembersResponse() => ToResponse().Members;

    public IReadOnlyList<string> MemberIds()
    {
        lock (_sync) return _members.Keys.ToList();
    }

    public IReadOnlyList<string> ConnectionIds()
    {
        lock (_sync) return _members.Values.SelectMany(x => x.ConnectionIds).ToList();
    }

    private static void EnsureValidContent(CreateWatchPartyRequest content)
    {
        if (content.ContentType is not ("movie" or "series"))
            throw new ArgumentException("Tipo de conteúdo inválido.");
        if (string.IsNullOrWhiteSpace(content.ContentId) || content.ContentId.Length > 100)
            throw new ArgumentException("Título inválido.");
        if (string.IsNullOrWhiteSpace(content.Title) || content.Title.Length > 300)
            throw new ArgumentException("Título inválido.");
        if (content.Audio is not ("dub" or "sub"))
            throw new ArgumentException("Áudio inválido.");
        if (content.Poster?.Length > 2048 || content.EpisodeId?.Length > 100)
            throw new ArgumentException("Dados do título inválidos.");
    }
}
