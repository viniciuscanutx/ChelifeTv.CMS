using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Response;
using XerifeTv.CMS.Modules.Content.Interfaces;
using XerifeTv.CMS.Modules.Integrations.Imdb.Services;
using XerifeTv.CMS.Modules.Movie.Interfaces;
using XerifeTv.CMS.Modules.Series;
using XerifeTv.CMS.Modules.Series.Interfaces;

namespace XerifeTv.CMS.Modules.Content.Details;

// Busca detalhes publicos no TMDB sem gravar nada; falha do TMDB devolve DTO vazio
public class DetailsService(
    IMovieRepository _movieRepository,
    ISeriesRepository _seriesRepository,
    IImdbService _imdbService) : IDetailsService
{
    public async Task<Result<MovieDetailsContentV2ResponseDto>> GetMovieDetailsAsync(string movieId)
    {
        try
        {
            var movie = await _movieRepository.GetAsync(movieId);

            if (movie is null || movie.Disabled)
                return Result<MovieDetailsContentV2ResponseDto>.Failure(new("404", "Conteudo nao encontrado"));

            var externalId = !string.IsNullOrWhiteSpace(movie.TmdbId) ? movie.TmdbId : movie.ImdbId;
            if (string.IsNullOrWhiteSpace(externalId))
                return Result<MovieDetailsContentV2ResponseDto>.Success(MovieDetailsContentV2ResponseDto.Empty);

            var details = await _imdbService.GetMovieDetailsAsync(externalId.Trim());
            if (details.IsFailure || details.Data is null)
                return Result<MovieDetailsContentV2ResponseDto>.Success(MovieDetailsContentV2ResponseDto.Empty);

            var collection = await GetCollectionAsync(details.Data.BelongsToCollection?.Id);

            return Result<MovieDetailsContentV2ResponseDto>.Success(TmdbDetailsMapper.FromMovie(details.Data, collection));
        }
        catch (Exception ex)
        {
            return Result<MovieDetailsContentV2ResponseDto>.Failure(new("500", ex.Message));
        }
    }

    public async Task<Result<SeriesDetailsContentV2ResponseDto>> GetSeriesDetailsAsync(string seriesId)
    {
        try
        {
            var series = await _seriesRepository.GetAsync(seriesId);

            if (series is null || series.Disabled)
                return Result<SeriesDetailsContentV2ResponseDto>.Failure(new("404", "Conteudo nao encontrado"));

            var tmdbId = await ResolveSeriesTmdbIdAsync(series);
            if (tmdbId is null)
                return Result<SeriesDetailsContentV2ResponseDto>.Success(SeriesDetailsContentV2ResponseDto.Empty);

            var details = await _imdbService.GetSeriesDetailsAsync(tmdbId.Value);
            if (details.IsFailure || details.Data is null)
                return Result<SeriesDetailsContentV2ResponseDto>.Success(SeriesDetailsContentV2ResponseDto.Empty);

            return Result<SeriesDetailsContentV2ResponseDto>.Success(TmdbDetailsMapper.FromSeries(details.Data));
        }
        catch (Exception ex)
        {
            return Result<SeriesDetailsContentV2ResponseDto>.Failure(new("500", ex.Message));
        }
    }

    public async Task<Result<SeasonDetailsContentV2ResponseDto>> GetSeasonDetailsAsync(string seriesId, int seasonNumber)
    {
        try
        {
            var series = await _seriesRepository.GetAsync(seriesId);

            if (series is null || series.Disabled)
                return Result<SeasonDetailsContentV2ResponseDto>.Failure(new("404", "Conteudo nao encontrado"));

            var tmdbId = await ResolveSeriesTmdbIdAsync(series);
            if (tmdbId is null)
                return Result<SeasonDetailsContentV2ResponseDto>.Success(SeasonDetailsContentV2ResponseDto.Empty);

            var season = await _imdbService.GetSeasonDetailsAsync(tmdbId.Value, seasonNumber);
            if (season.IsFailure || season.Data is null)
                return Result<SeasonDetailsContentV2ResponseDto>.Success(SeasonDetailsContentV2ResponseDto.Empty);

            return Result<SeasonDetailsContentV2ResponseDto>.Success(TmdbDetailsMapper.FromSeason(season.Data));
        }
        catch (Exception ex)
        {
            return Result<SeasonDetailsContentV2ResponseDto>.Failure(new("500", ex.Message));
        }
    }

    // Colecao e opcional: falha nela nao derruba os detalhes
    private async Task<MovieCollectionContentV2ResponseDto?> GetCollectionAsync(int? collectionId)
    {
        if (collectionId is null or <= 0) return null;

        var collection = await _imdbService.GetCollectionAsync(collectionId.Value);
        if (collection.IsFailure || collection.Data is null) return null;

        var tmdbIds = collection.Data.Parts.Select(p => p.Id.ToString()).ToList();
        var catalogMovies = await _movieRepository.GetEnabledByTmdbIdsOrTitlesAsync(tmdbIds, []);

        var catalogIdByTmdbId = catalogMovies
            .Where(m => !string.IsNullOrWhiteSpace(m.TmdbId))
            .GroupBy(m => m.TmdbId)
            .ToDictionary(g => g.Key, g => g.First().Id);

        return TmdbDetailsMapper.ToCollection(collection.Data, catalogIdByTmdbId);
    }

    // O TMDB so aceita o id dele; sem ele, resolve pelo ImdbId
    private async Task<int?> ResolveSeriesTmdbIdAsync(SeriesEntity series)
    {
        if (int.TryParse(series.TmdbId, out var storedId) && storedId > 0) return storedId;
        if (string.IsNullOrWhiteSpace(series.ImdbId)) return null;

        var found = await _imdbService.GetAllResultsByImdbIdAsync(series.ImdbId.Trim());
        var tvId = found.Data?.TvResults.FirstOrDefault()?.Id ?? 0;

        return tvId > 0 ? tvId : null;
    }
}
