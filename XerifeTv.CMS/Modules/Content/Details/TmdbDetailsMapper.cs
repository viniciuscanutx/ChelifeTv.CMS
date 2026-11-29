using System.Globalization;
using XerifeTv.CMS.Modules.Content.Dtos.Response;
using XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;

namespace XerifeTv.CMS.Modules.Content.Details;

public static class TmdbDetailsMapper
{
    private static readonly Dictionary<string, string> MovieStatus = new()
    {
        ["Released"] = "Lançado",
        ["Post Production"] = "Pós-produção",
        ["In Production"] = "Em produção",
        ["Planned"] = "Planejado",
        ["Rumored"] = "Rumor",
        ["Canceled"] = "Cancelado"
    };

    private static readonly Dictionary<string, string> SeriesStatus = new()
    {
        ["Returning Series"] = "Em exibição",
        ["Ended"] = "Finalizada",
        ["Canceled"] = "Cancelada",
        ["In Production"] = "Em produção",
        ["Planned"] = "Planejada",
        ["Pilot"] = "Piloto"
    };

    private static readonly string[] TrailerTypeOrder = ["Trailer", "Teaser"];

    public static MovieDetailsContentV2ResponseDto FromMovie(
        GetMediaDetailsResponseDto movie, MovieCollectionContentV2ResponseDto? collection)
        => new(
            TranslateStatus(movie.Status, MovieStatus),
            NormalizeDate(movie.ReleaseDate),
            ToCompanies(movie.ProductionCompanies),
            ToTrailers(movie.Videos),
            collection);

    public static SeriesDetailsContentV2ResponseDto FromSeries(GetMediaDetailsResponseDto series)
        => new(
            TranslateStatus(series.Status, SeriesStatus),
            NormalizeDate(series.FirstAirDate),
            ToCompanies(series.Networks),
            ToCompanies(series.ProductionCompanies),
            ToTrailers(series.Videos),
            ToSeasons(series.Seasons));

    public static SeasonDetailsContentV2ResponseDto FromSeason(GetSeasonDetailsResponseDto season)
        => new([.. season.Episodes
            .OrderBy(e => e.EpisodeNumber)
            .Select(e => new SeasonEpisodeContentV2ResponseDto(
                e.EpisodeNumber,
                e.Name,
                string.IsNullOrWhiteSpace(e.Overview) ? null : e.Overview,
                NormalizeDate(e.AirDate),
                e.VoteAverage > 0 ? Math.Round(e.VoteAverage, 1) : null,
                ImageUrl("w780", e.StillPath)))]);

    public static MovieCollectionContentV2ResponseDto ToCollection(
        GetCollectionResponseDto collection, IReadOnlyDictionary<string, string> catalogIdByTmdbId)
        => new(
            collection.Name,
            [.. collection.Parts
                .OrderBy(p => ParseDate(p.ReleaseDate) ?? DateTime.MaxValue)
                .Select(p => new CollectionPartContentV2ResponseDto(
                    p.Id,
                    p.Title,
                    ParseDate(p.ReleaseDate)?.Year,
                    ImageUrl("w780", p.BackdropPath),
                    ImageUrl("w342", p.PosterPath),
                    catalogIdByTmdbId.GetValueOrDefault(p.Id.ToString())))]);

    private static string? TranslateStatus(string? status, Dictionary<string, string> map)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        return map.GetValueOrDefault(status, status);
    }

    private static List<CompanyContentV2ResponseDto> ToCompanies(IEnumerable<GetMediaDetailsResponseDto.CompanyDto> companies)
        => [.. companies
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .Select(c => new CompanyContentV2ResponseDto(c.Name, ImageUrl("w185", c.LogoPath)))];

    private static List<TrailerContentV2ResponseDto> ToTrailers(GetMediaDetailsResponseDto.VideosDto? videos)
        => [.. (videos?.Results ?? [])
            .Where(v => v.Site == "YouTube" && !string.IsNullOrWhiteSpace(v.Key))
            .OrderBy(v => TypeRank(v.Type))
            .ThenByDescending(v => v.Official)
            .ThenByDescending(v => v.PublishedAt ?? DateTime.MinValue)
            .Select(v => new TrailerContentV2ResponseDto(
                v.Key!,
                v.Name ?? string.Empty,
                v.Type ?? string.Empty,
                v.PublishedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))];

    private static int TypeRank(string? type)
    {
        var index = Array.IndexOf(TrailerTypeOrder, type);
        return index >= 0 ? index : TrailerTypeOrder.Length;
    }

    // Temporada 0 (especiais) vai para o final
    private static List<SeasonSummaryContentV2ResponseDto> ToSeasons(IEnumerable<GetMediaDetailsResponseDto.SeasonDto> seasons)
        => [.. seasons
            .OrderBy(s => s.SeasonNumber == 0)
            .ThenBy(s => s.SeasonNumber)
            .Select(s => new SeasonSummaryContentV2ResponseDto(
                s.SeasonNumber, s.Name, ImageUrl("w342", s.PosterPath), s.EpisodeCount, NormalizeDate(s.AirDate)))];

    private static string? ImageUrl(string size, string? path)
        => string.IsNullOrWhiteSpace(path) ? null : $"https://image.tmdb.org/t/p/{size}{path}";

    private static DateTime? ParseDate(string? value)
        => DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static string? NormalizeDate(string? value)
        => ParseDate(value)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
