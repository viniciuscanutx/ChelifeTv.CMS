using XerifeTv.CMS.Modules.Abstractions.Entities;

namespace XerifeTv.CMS.Modules.SiteWatched;

public class WatchedEntity : BaseEntity
{
    public string SiteUserId { get; set; } = string.Empty;
    public string ContentId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? EpisodeId { get; set; }
    public int? Season { get; set; }
}
