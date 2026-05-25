using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConfigChangeController : ControllerBase
{
    private readonly ConfigChangeService _configChangeService;

    public ConfigChangeController(ConfigChangeService configChangeService)
    {
        _configChangeService = configChangeService;
    }

    [HttpPost]
    public ActionResult<ApiResponse> ProposeChange([FromBody] ConfigChangeRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _configChangeService.ProposeChange(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{voteId}/vote")]
    public ActionResult<ApiResponse> Vote(int voteId, [FromBody] ConfigVoteRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _configChangeService.Vote(voteId, request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("pending")]
    public ActionResult<ApiResponse<List<ConfigChangeResponse>>> GetPendingChanges()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _configChangeService.GetPendingChanges(member.RoomId);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
