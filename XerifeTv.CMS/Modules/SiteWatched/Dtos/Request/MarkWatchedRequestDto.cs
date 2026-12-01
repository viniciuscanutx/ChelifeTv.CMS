namespace XerifeTv.CMS.Modules.SiteWatched.Dtos.Request;

public record MarkWatchedRequestDto(
    string ContentId,
    string Type,
    int? Season = null,
    List<string>? EpisodeIds = null);
