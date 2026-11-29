using Newtonsoft.Json;

namespace XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;

public class GetMediaDetailsResponseDto
{
    [JsonProperty("id")]
    public int Id { get; set; }

    [JsonProperty("status")]
    public string? Status { get; set; }

    [JsonProperty("release_date")]
    public string? ReleaseDate { get; set; }

    [JsonProperty("first_air_date")]
    public string? FirstAirDate { get; set; }

    [JsonProperty("production_companies")]
    public List<CompanyDto> ProductionCompanies { get; set; } = [];

    [JsonProperty("networks")]
    public List<CompanyDto> Networks { get; set; } = [];

    [JsonProperty("belongs_to_collection")]
    public CollectionRefDto? BelongsToCollection { get; set; }

    [JsonProperty("seasons")]
    public List<SeasonDto> Seasons { get; set; } = [];

    [JsonProperty("videos")]
    public VideosDto? Videos { get; set; }

    public class CompanyDto
    {
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("logo_path")]
        public string? LogoPath { get; set; }
    }

    public class CollectionRefDto
    {
        [JsonProperty("id")]
        public int Id { get; set; }
    }

    public class SeasonDto
    {
        [JsonProperty("season_number")]
        public int SeasonNumber { get; set; }

        [JsonProperty("name")]
        public string? Name { get; set; }

        [JsonProperty("poster_path")]
        public string? PosterPath { get; set; }

        [JsonProperty("episode_count")]
        public int EpisodeCount { get; set; }

        [JsonProperty("air_date")]
        public string? AirDate { get; set; }
    }

    public class VideosDto
    {
        [JsonProperty("results")]
        public List<VideoDto> Results { get; set; } = [];
    }

    public class VideoDto
    {
        [JsonProperty("key")]
        public string? Key { get; set; }

        [JsonProperty("name")]
        public string? Name { get; set; }

        [JsonProperty("site")]
        public string? Site { get; set; }

        [JsonProperty("type")]
        public string? Type { get; set; }

        [JsonProperty("official")]
        public bool Official { get; set; }

        [JsonProperty("published_at")]
        public DateTime? PublishedAt { get; set; }
    }
}
