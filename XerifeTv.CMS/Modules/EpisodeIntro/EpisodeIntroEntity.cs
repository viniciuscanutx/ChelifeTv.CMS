using XerifeTv.CMS.Modules.Abstractions.Entities;

namespace XerifeTv.CMS.Modules.EpisodeIntro;

// Copia local da marcacao de abertura; sem Start/End = consultado e nao encontrado
public class EpisodeIntroEntity : BaseEntity
{
    private const int DurationToleranceSeconds = 10;
    private static readonly TimeSpan FoundLifetime = TimeSpan.FromDays(30);
    private static readonly TimeSpan NotFoundLifetime = TimeSpan.FromDays(7);

    public string SeriesId { get; set; } = string.Empty;
    public int Season { get; set; }
    public int EpisodeNumber { get; set; }
    public int DurationSeconds { get; set; }
    public double? StartSeconds { get; set; }
    public double? EndSeconds { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;

    // Duracoes quase iguais sao a mesma versao do episodio
    public static string BuildId(string seriesId, int season, int episodeNumber, int durationSeconds)
    {
        var durationGroup = (int)Math.Round(durationSeconds / (double)DurationToleranceSeconds);
        return $"{seriesId}_{season}_{episodeNumber}_{durationGroup}";
    }

    public bool IsFresh(DateTime now)
        => now - FetchedAt < (EndSeconds is null ? NotFoundLifetime : FoundLifetime);
}
