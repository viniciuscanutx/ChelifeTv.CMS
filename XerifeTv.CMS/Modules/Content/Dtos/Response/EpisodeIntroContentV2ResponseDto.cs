using System.Text.Json.Serialization;
using XerifeTv.CMS.Modules.EpisodeIntro;

namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public record EpisodeIntroContentV2ResponseDto(double? StartSeconds, double? EndSeconds)
{
    public static EpisodeIntroContentV2ResponseDto Empty => new(null, null);

    [JsonIgnore]
    public bool IsEmpty => EndSeconds is null;

    public static EpisodeIntroContentV2ResponseDto FromEntity(EpisodeIntroEntity entity)
        => new(entity.StartSeconds, entity.EndSeconds);
}
