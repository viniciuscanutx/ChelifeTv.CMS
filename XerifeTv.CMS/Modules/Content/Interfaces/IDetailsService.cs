using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Response;

namespace XerifeTv.CMS.Modules.Content.Interfaces;

public interface IDetailsService
{
    Task<Result<MovieDetailsContentV2ResponseDto>> GetMovieDetailsAsync(string movieId);
    Task<Result<SeriesDetailsContentV2ResponseDto>> GetSeriesDetailsAsync(string seriesId);
    Task<Result<SeasonDetailsContentV2ResponseDto>> GetSeasonDetailsAsync(string seriesId, int seasonNumber);
}
