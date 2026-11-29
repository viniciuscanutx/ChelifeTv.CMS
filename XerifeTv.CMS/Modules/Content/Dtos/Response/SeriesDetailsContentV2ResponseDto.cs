using System.Text.Json.Serialization;

namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public record SeriesDetailsContentV2ResponseDto(
    string? Status,
    string? FirstAirDate,
    IReadOnlyList<CompanyContentV2ResponseDto> Networks,
    IReadOnlyList<CompanyContentV2ResponseDto> ProductionCompanies,
    IReadOnlyList<TrailerContentV2ResponseDto> Trailers,
    IReadOnlyList<SeasonSummaryContentV2ResponseDto> Seasons)
{
    public static SeriesDetailsContentV2ResponseDto Empty => new(null, null, [], [], [], []);

    [JsonIgnore]
    public bool IsEmpty => Status is null && FirstAirDate is null && Networks.Count == 0
        && ProductionCompanies.Count == 0 && Trailers.Count == 0 && Seasons.Count == 0;
}

public record SeasonSummaryContentV2ResponseDto(
    int SeasonNumber,
    string? Name,
    string? PosterURL,
    int EpisodeCount,
    string? AirDate);
