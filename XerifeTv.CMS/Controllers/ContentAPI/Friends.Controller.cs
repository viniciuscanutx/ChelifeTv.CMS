using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using XerifeTv.CMS.Modules.SiteFriendship;
using XerifeTv.CMS.Modules.SiteUser.Interfaces;

namespace XerifeTv.CMS.Controllers.ContentAPI;

[Route("Api/Friends")]
public sealed class FriendsController(ISiteUserRepository users, ISiteFriendshipService friends) : SiteAccountController(users)
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await friends.GetAsync(CurrentUserId));

    [HttpGet("Search")]
    public async Task<IActionResult> Search([FromQuery, StringLength(100)] string term = "")
        => Ok(await friends.SearchAsync(CurrentUserId, term));

    [HttpPost("Requests")]
    public async Task<IActionResult> SendRequest(FriendRequestRequest request)
    {
        await friends.RequestAsync(CurrentUserId, request.UserId);
        return NoContent();
    }

    [HttpPost("Requests/{userId}/Accept")]
    public async Task<IActionResult> Accept(string userId)
    {
        await friends.AcceptAsync(CurrentUserId, userId);
        return NoContent();
    }

    // Recusa um pedido recebido ou cancela um enviado
    [HttpDelete("Requests/{userId}")]
    public async Task<IActionResult> DeleteRequest(string userId)
    {
        await friends.DeleteRequestAsync(CurrentUserId, userId);
        return NoContent();
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> Remove(string userId)
    {
        await friends.RemoveFriendAsync(CurrentUserId, userId);
        return NoContent();
    }
}
