using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.SiteWatched.Dtos.Request;
using XerifeTv.CMS.Modules.SiteWatched.Dtos.Response;

namespace XerifeTv.CMS.Modules.SiteWatched.Interfaces;

public interface ISiteWatchedService
{
    Task<Result<WatchedStateResponseDto>> GetAsync(string siteUserId, string contentId);
    Task<Result<WatchedStateResponseDto>> MarkAsync(string siteUserId, MarkWatchedRequestDto dto);
    Task<Result<WatchedStateResponseDto>> UnmarkAsync(string siteUserId, MarkWatchedRequestDto dto);
}
