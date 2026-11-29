using System.Text.Json.Serialization;

namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public record MovieDetailsContentV2ResponseDto(
    string? Status,
    string? ReleaseDate,
    IReadOnlyList<CompanyContentV2ResponseDto> ProductionCompanies,
    IReadOnlyList<TrailerContentV2ResponseDto> Trailers,
    MovieCollectionContentV2ResponseDto? Collection)
{
    public static MovieDetailsContentV2ResponseDto Empty => new(null, null, [], [], null);

    [JsonIgnore]
    public bool IsEmpty => Status is null && ReleaseDate is null && ProductionCompanies.Count == 0 && Trailers.Count == 0 && Collection is null;
}

public record MovieCollectionContentV2ResponseDto(string? Name, IReadOnlyList<CollectionPartContentV2ResponseDto> Parts);

public record CollectionPartContentV2ResponseDto(
    int TmdbId,
    string? Title,
    int? Year,
    string? BackdropURL,
    string? PosterURL,
    string? CatalogId);
