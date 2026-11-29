using Newtonsoft.Json;

namespace XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;

public class GetSeasonDetailsResponseDto
{
    [JsonProperty("episodes")]
    public List<EpisodeDto> Episodes { get; set; } = [];

    public class EpisodeDto
    {
        [JsonProperty("episode_number")]
        public int EpisodeNumber { get; set; }

        [JsonProperty("name")]
        public string? Name { get; set; }

        [JsonProperty("overview")]
        public string? Overview { get; set; }

        [JsonProperty("air_date")]
        public string? AirDate { get; set; }

        [JsonProperty("vote_average")]
        public double VoteAverage { get; set; }

        [JsonProperty("still_path")]
        public string? StillPath { get; set; }
    }
}
