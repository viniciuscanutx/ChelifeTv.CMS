using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using XerifeTv.CMS.Modules.SiteWatched.Dtos.Request;
using XerifeTv.CMS.Modules.SiteWatched.Interfaces;

namespace XerifeTv.CMS.Controllers.ContentAPI;

[Route("Api/Watched")]
[ApiController]
[EnableCors("AuthApi")]
[Authorize(AuthenticationSchemes = "SiteJwt")]
public class WatchedController(
	ISiteWatchedService _service) : ControllerBase
{
	[HttpGet("{contentId}")]
	public async Task<IActionResult> Get(string contentId)
	{
		var response = await _service.GetAsync(CurrentUserId, contentId);

		if (response.IsFailure)
			return BadRequest(response.Error.Description);

		return Ok(response.Data);
	}

	[HttpPost]
	public async Task<IActionResult> Mark(MarkWatchedRequestDto dto)
	{
		var response = await _service.MarkAsync(CurrentUserId, dto);

		if (response.IsFailure)
			return BadRequest(response.Error.Description);

		return Ok(response.Data);
	}

	[HttpPost("Remove")]
	public async Task<IActionResult> Unmark(MarkWatchedRequestDto dto)
	{
		var response = await _service.UnmarkAsync(CurrentUserId, dto);

		if (response.IsFailure)
			return BadRequest(response.Error.Description);

		return Ok(response.Data);
	}

	private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
