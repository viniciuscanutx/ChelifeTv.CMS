using XerifeTv.CMS.Modules.Abstractions.Entities;

namespace XerifeTv.CMS.Modules.SiteFriendship;

public class SiteFriendshipEntity : BaseEntity
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";

    public string RequesterId { get; set; } = string.Empty;
    public string AddresseeId { get; set; } = string.Empty;
    public string Status { get; set; } = Pending;
    public DateTime? AcceptedAt { get; set; }

    // Um documento por par, nos dois sentidos
    public static string PairId(string userA, string userB)
        => string.CompareOrdinal(userA, userB) < 0 ? $"{userA}:{userB}" : $"{userB}:{userA}";

    public string OtherUserId(string userId) => RequesterId == userId ? AddresseeId : RequesterId;
}
