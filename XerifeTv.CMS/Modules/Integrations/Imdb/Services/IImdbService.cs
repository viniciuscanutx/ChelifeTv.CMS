using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;

namespace XerifeTv.CMS.Modules.Integrations.Imdb.Services;

public interface IImdbService
{
    Task<Result<GetAllResultsByImdbIdResponseDto?>> GetAllResultsByImdbIdAsync(string imdbId);
    Task<Result<GetMovieByImdbResponseDto?>> GetMovieByImdbIdAsync(string imdbId);
    Task<Result<GetSeriesByImdbResponseDto?>> GetSeriesByImdbIdAsync(string imdbId);
    Task<Result<GetSeriesEpisodesBySeasonResponseDto?>> GetSeriesEpisodesBySeasonAsync(string imdbId, int season);
    Task<Result<SearchMoviesByNameResponseDto?>> SearchMoviesByNameAsync(string query);
    Task<Result<SearchSeriesByNameResponseDto?>> SearchSeriesByNameAsync(string query);
    Task<Result<GetMovieByImdbResponseDto?>> GetMovieByTmdbIdAsync(int tmdbId);
    Task<Result<GetSeriesByImdbResponseDto?>> GetSeriesByTmdbIdAsync(int tmdbId);
    Task<Result<GetMovieCreditsResponseDto?>> GetMovieCreditsAsync(string tmdbOrImdbId);
    Task<Result<GetSeriesCreditsResponseDto?>> GetSeriesCreditsAsync(int tmdbId);
    Task<Result<GetPersonResponseDto?>> GetPersonAsync(int personId, string language, bool includeCredits);
    Task<Result<GetMediaDetailsResponseDto?>> GetMovieDetailsAsync(string tmdbOrImdbId);
    Task<Result<GetMediaDetailsResponseDto?>> GetSeriesDetailsAsync(int tmdbId);
    Task<Result<GetCollectionResponseDto?>> GetCollectionAsync(int collectionId);
    Task<Result<GetSeasonDetailsResponseDto?>> GetSeasonDetailsAsync(int tmdbId, int seasonNumber);
}