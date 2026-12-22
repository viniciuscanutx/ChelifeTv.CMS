using System.Net;
using Newtonsoft.Json;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Integrations.IntroDb.Dtos;

namespace XerifeTv.CMS.Modules.Integrations.IntroDb.Services;

public class IntroDbService(IHttpClientFactory _httpClientFactory) : IIntroDbService
{
    public const string HttpClientName = "TheIntroDb";

    public async Task<Result<GetEpisodeSegmentsResponseDto>> GetEpisodeSegmentsAsync(
        string? tmdbId, string? imdbId, int season, int episodeNumber, int durationSeconds)
    {
        try
        {
            var identity = !string.IsNullOrWhiteSpace(tmdbId)
                ? $"tmdb_id={Uri.EscapeDataString(tmdbId.Trim())}"
                : $"imdb_id={Uri.EscapeDataString(imdbId?.Trim() ?? string.Empty)}";
            var duration = durationSeconds > 0 ? $"&duration_ms={durationSeconds * 1000L}" : string.Empty;

            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync($"media?{identity}&season={season}&episode={episodeNumber}{duration}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return Result<GetEpisodeSegmentsResponseDto>.Failure(new("404", "Episodio sem marcacoes"));

            if (!response.IsSuccessStatusCode)
                return Result<GetEpisodeSegmentsResponseDto>.Failure(
                    new("400", $"TheIntroDB retornou: {(int)response.StatusCode}"));

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<GetEpisodeSegmentsResponseDto>(json);

            return result is null
                ? Result<GetEpisodeSegmentsResponseDto>.Failure(new("400", "TheIntroDB retornou vazio"))
                : Result<GetEpisodeSegmentsResponseDto>.Success(result);
        }
        catch (Exception ex)
        {
            return Result<GetEpisodeSegmentsResponseDto>.Failure(new("500", ex.InnerException?.Message ?? ex.Message));
        }
    }
}
