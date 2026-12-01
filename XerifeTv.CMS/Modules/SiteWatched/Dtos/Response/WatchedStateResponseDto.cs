namespace XerifeTv.CMS.Modules.SiteWatched.Dtos.Response;

public record WatchedStateResponseDto(bool Watched, IEnumerable<string> EpisodeIds);
