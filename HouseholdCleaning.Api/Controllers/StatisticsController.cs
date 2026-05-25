using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatisticsController : ControllerBase
{
    private readonly StatisticsService _statisticsService;

    public StatisticsController(StatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    [HttpGet("my")]
    public ActionResult<ApiResponse<MemberStatsResponse>> GetMemberStats()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _statisticsService.GetMemberStats(member.RoomId, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("room")]
    public ActionResult<ApiResponse<RoomStatsResponse>> GetRoomStats()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _statisticsService.GetRoomStats(member.RoomId);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("members")]
    public ActionResult<ApiResponse<List<MemberStatsResponse>>> GetMemberStatsList()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _statisticsService.GetMemberStatsList(member.RoomId);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
