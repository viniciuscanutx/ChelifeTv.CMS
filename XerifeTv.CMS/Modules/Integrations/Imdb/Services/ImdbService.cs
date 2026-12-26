using Newtonsoft.Json;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;

namespace XerifeTv.CMS.Modules.Integrations.Imdb.Services;

public class ImdbService(IConfiguration _configuration, IHttpClientFactory _httpClientFactory) : IImdbService
{
    public async Task<Result<GetAllResultsByImdbIdResponseDto?>> GetAllResultsByImdbIdAsync(string imdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/find/{imdbId}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&external_source=imdb_id&language=pt-BR");

            if (!response.IsSuccessStatusCode)
                return Result<GetAllResultsByImdbIdResponseDto?>.Failure(
                    new Error("400", $"[{imdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetAllResultsByImdbIdResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetAllResultsByImdbIdResponseDto?>.Failure(
                    new Error("404", $"Imdb ID: {imdbId} invalido"));

            return Result<GetAllResultsByImdbIdResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetAllResultsByImdbIdResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetMovieByImdbResponseDto?>> GetMovieByImdbIdAsync(string imdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/movie/{imdbId}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync(
                $"{url}?api_key={tmdbKey}&language=pt-BR&page=1&append_to_response=images&include_image_language=pt,en,null");

            if (!response.IsSuccessStatusCode)
                return Result<GetMovieByImdbResponseDto?>.Failure(
                    new Error(((int)response.StatusCode).ToString(), $"[{imdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetMovieByImdbResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetMovieByImdbResponseDto?>.Failure(
                    new Error("404", $"Imdb ID: {imdbId} invalido"));

            return Result<GetMovieByImdbResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetMovieByImdbResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetSeriesByImdbResponseDto?>> GetSeriesByImdbIdAsync(string imdbId)
    {
        try
        {
            var allResults = await GetAllResultsByImdbIdAsync(imdbId);
            if (allResults.IsFailure)
                return Result<GetSeriesByImdbResponseDto?>.Failure(allResults.Error);

            var seriesResult = allResults.Data?.TvResults.FirstOrDefault();
            if (seriesResult == null)
                return Result<GetSeriesByImdbResponseDto?>.Failure(
                    new Error("404", $"[{imdbId}] serie invalida"));

            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/tv/{seriesResult.Id}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync(
                $"{url}?api_key={tmdbKey}&language=pt-BR&append_to_response=images&include_image_language=pt,en,null");

            if (!response.IsSuccessStatusCode)
                return Result<GetSeriesByImdbResponseDto?>.Failure(
                    new Error("400", $"[{imdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetSeriesByImdbResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetSeriesByImdbResponseDto?>.Failure(
                    new Error("404", $"Imdb ID: {imdbId} invalido"));

            return Result<GetSeriesByImdbResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetSeriesByImdbResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetSeriesEpisodesBySeasonResponseDto?>> GetSeriesEpisodesBySeasonAsync(string imdbId, int season)
    {
        try
        {
            var seriesResult = await GetSeriesByImdbIdAsync(imdbId);
            if (seriesResult.IsFailure)
                return Result<GetSeriesEpisodesBySeasonResponseDto?>.Failure(seriesResult.Error);

            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/tv/{seriesResult.Data?.Id}/season/{season}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&language=pt-BR");

            if (!response.IsSuccessStatusCode)
                return Result<GetSeriesEpisodesBySeasonResponseDto?>.Failure(
                    new Error("400", $"[{imdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetSeriesEpisodesBySeasonResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetSeriesEpisodesBySeasonResponseDto?>.Failure(
                    new Error("404", $"Imdb ID: {imdbId} invalido"));

            return Result<GetSeriesEpisodesBySeasonResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetSeriesEpisodesBySeasonResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<SearchMoviesByNameResponseDto?>> SearchMoviesByNameAsync(string query)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = "https://api.themoviedb.org/3/search/movie";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&query={Uri.EscapeDataString(query)}&language=pt-BR&page=1");

            if (!response.IsSuccessStatusCode)
                return Result<SearchMoviesByNameResponseDto?>.Failure(
                    new Error("400", $"[{query}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<SearchMoviesByNameResponseDto>(responseJsonString);

            if (result is null)
                return Result<SearchMoviesByNameResponseDto?>.Failure(
                    new Error("404", $"Nenhum filme encontrado para: {query}"));

            return Result<SearchMoviesByNameResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<SearchMoviesByNameResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<SearchSeriesByNameResponseDto?>> SearchSeriesByNameAsync(string query)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = "https://api.themoviedb.org/3/search/tv";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&query={Uri.EscapeDataString(query)}&language=pt-BR&page=1");

            if (!response.IsSuccessStatusCode)
                return Result<SearchSeriesByNameResponseDto?>.Failure(
                    new Error("400", $"[{query}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<SearchSeriesByNameResponseDto>(responseJsonString);

            if (result is null)
                return Result<SearchSeriesByNameResponseDto?>.Failure(
                    new Error("404", $"Nenhuma serie encontrada para: {query}"));

            return Result<SearchSeriesByNameResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<SearchSeriesByNameResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetMovieByImdbResponseDto?>> GetMovieByTmdbIdAsync(int tmdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/movie/{tmdbId}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync(
                $"{url}?api_key={tmdbKey}&language=pt-BR&append_to_response=images&include_image_language=pt,en,null");

            if (!response.IsSuccessStatusCode)
                return Result<GetMovieByImdbResponseDto?>.Failure(
                    new Error("400", $"[{tmdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetMovieByImdbResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetMovieByImdbResponseDto?>.Failure(
                    new Error("404", $"Tmdb ID: {tmdbId} invalido"));

            return Result<GetMovieByImdbResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetMovieByImdbResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetMovieCreditsResponseDto?>> GetMovieCreditsAsync(string tmdbOrImdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/movie/{Uri.EscapeDataString(tmdbOrImdbId)}/credits";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&language=pt-BR");

            if (!response.IsSuccessStatusCode)
                return Result<GetMovieCreditsResponseDto?>.Failure(
                    new Error("400", $"[{tmdbOrImdbId}] TMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetMovieCreditsResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetMovieCreditsResponseDto?>.Failure(
                    new Error("404", $"Creditos do filme {tmdbOrImdbId} nao encontrados"));

            return Result<GetMovieCreditsResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetMovieCreditsResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetSeriesCreditsResponseDto?>> GetSeriesCreditsAsync(int tmdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/tv/{tmdbId}/aggregate_credits";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&language=pt-BR");

            if (!response.IsSuccessStatusCode)
                return Result<GetSeriesCreditsResponseDto?>.Failure(
                    new Error("400", $"[{tmdbId}] TMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetSeriesCreditsResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetSeriesCreditsResponseDto?>.Failure(
                    new Error("404", $"Creditos da serie {tmdbId} nao encontrados"));

            return Result<GetSeriesCreditsResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetSeriesCreditsResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetPersonResponseDto?>> GetPersonAsync(int personId, string language, bool includeCredits)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/person/{personId}";
            var tmdbKey = _configuration["Tmdb:Key"];
            var append = includeCredits ? "&append_to_response=combined_credits" : string.Empty;

            var response = await client.GetAsync($"{url}?api_key={tmdbKey}&language={language}{append}");

            if (!response.IsSuccessStatusCode)
                return Result<GetPersonResponseDto?>.Failure(
                    new Error("400", $"[{personId}] TMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetPersonResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetPersonResponseDto?>.Failure(
                    new Error("404", $"Pessoa {personId} nao encontrada"));

            return Result<GetPersonResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetPersonResponseDto?>.Failure(error);
        }
    }

    public Task<Result<GetMediaDetailsResponseDto?>> GetMovieDetailsAsync(string tmdbOrImdbId)
        => GetTmdbAsync<GetMediaDetailsResponseDto>(
            $"movie/{Uri.EscapeDataString(tmdbOrImdbId)}", "&append_to_response=videos&include_video_language=pt,en,null");

    public Task<Result<GetMediaDetailsResponseDto?>> GetSeriesDetailsAsync(int tmdbId)
        => GetTmdbAsync<GetMediaDetailsResponseDto>(
            $"tv/{tmdbId}", "&append_to_response=videos&include_video_language=pt,en,null");

    public Task<Result<GetCollectionResponseDto?>> GetCollectionAsync(int collectionId)
        => GetTmdbAsync<GetCollectionResponseDto>($"collection/{collectionId}", string.Empty);

    public Task<Result<GetSeasonDetailsResponseDto?>> GetSeasonDetailsAsync(int tmdbId, int seasonNumber)
        => GetTmdbAsync<GetSeasonDetailsResponseDto>($"tv/{tmdbId}/season/{seasonNumber}", string.Empty);

    // GET generico no TMDB em pt-BR
    private async Task<Result<T?>> GetTmdbAsync<T>(string path, string extraQuery) where T : class
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync($"https://api.themoviedb.org/3/{path}?api_key={tmdbKey}&language=pt-BR{extraQuery}");

            if (!response.IsSuccessStatusCode)
                return Result<T?>.Failure(new Error("400", $"[{path}] TMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<T>(responseJsonString);

            if (result is null)
                return Result<T?>.Failure(new Error("404", $"[{path}] nao encontrado"));

            return Result<T?>.Success(result);
        }
        catch (Exception ex)
        {
            return Result<T?>.Failure(new Error("500", ex.InnerException?.Message ?? ex.Message));
        }
    }

    public async Task<Result<GetSeriesByImdbResponseDto?>> GetSeriesByTmdbIdAsync(int tmdbId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.themoviedb.org/3/tv/{tmdbId}";
            var tmdbKey = _configuration["Tmdb:Key"];

            var response = await client.GetAsync(
                $"{url}?api_key={tmdbKey}&language=pt-BR&append_to_response=external_ids,images&include_image_language=pt,en,null");

            if (!response.IsSuccessStatusCode)
                return Result<GetSeriesByImdbResponseDto?>.Failure(
                    new Error("400", $"[{tmdbId}] IMDB API retornou: {response.ReasonPhrase}"));

            var responseJsonString = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetSeriesByImdbResponseDto>(responseJsonString);

            if (result is null)
                return Result<GetSeriesByImdbResponseDto?>.Failure(
                    new Error("404", $"Tmdb ID: {tmdbId} invalido"));

            return Result<GetSeriesByImdbResponseDto?>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetSeriesByImdbResponseDto?>.Failure(error);
        }
    }
}