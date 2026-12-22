using Newtonsoft.Json;

namespace XerifeTv.CMS.Modules.Integrations.IntroDb.Dtos;

public class GetEpisodeSegmentsResponseDto
{
    [JsonProperty("intro")]
    public List<SegmentDto> Intro { get; set; } = [];

    public class SegmentDto
    {
        // null = comeca junto com o video
        [JsonProperty("start_ms")]
        public long? StartMs { get; set; }

        [JsonProperty("end_ms")]
        public long? EndMs { get; set; }
    }
}
