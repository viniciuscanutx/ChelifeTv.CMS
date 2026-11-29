using System.Text.Json.Serialization;

namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public record SeasonDetailsContentV2ResponseDto(IReadOnlyList<SeasonEpisodeContentV2ResponseDto> Episodes)
{
    public static SeasonDetailsContentV2ResponseDto Empty => new([]);

    [JsonIgnore]
    public bool IsEmpty => Episodes.Count == 0;
}

public record SeasonEpisodeContentV2ResponseDto(
    int EpisodeNumber,
    string? Name,
    string? Overview,
    string? AirDate,
    double? VoteAverage,
    string? StillURL);
