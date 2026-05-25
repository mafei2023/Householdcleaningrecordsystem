using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScheduleRequestController : ControllerBase
{
    private readonly ScheduleRequestService _scheduleRequestService;

    public ScheduleRequestController(ScheduleRequestService scheduleRequestService)
    {
        _scheduleRequestService = scheduleRequestService;
    }

    [HttpPost]
    public ActionResult<ApiResponse> CreateRequest([FromBody] CreateScheduleRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleRequestService.CreateRequest(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{requestId}/vote")]
    public ActionResult<ApiResponse> Vote(int requestId, [FromBody] VoteRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleRequestService.Vote(requestId, request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("pending")]
    public ActionResult<ApiResponse<List<ScheduleRequestResponse>>> GetPendingRequests()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleRequestService.GetPendingRequests(member.RoomId, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
