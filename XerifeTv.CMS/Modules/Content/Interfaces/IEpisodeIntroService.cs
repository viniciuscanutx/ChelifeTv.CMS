using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Response;

namespace XerifeTv.CMS.Modules.Content.Interfaces;

public interface IEpisodeIntroService
{
    Task<Result<EpisodeIntroContentV2ResponseDto>> GetEpisodeIntroAsync(
        string seriesId, int seasonNumber, int episodeNumber, int durationSeconds);
}
