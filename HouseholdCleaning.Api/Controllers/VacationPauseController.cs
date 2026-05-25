using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VacationPauseController : ControllerBase
{
    private readonly VacationPauseService _vacationPauseService;

    public VacationPauseController(VacationPauseService vacationPauseService)
    {
        _vacationPauseService = vacationPauseService;
    }

    [HttpPost]
    public ActionResult<ApiResponse> CreatePause([FromBody] CreatePauseRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _vacationPauseService.CreatePause(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{pauseId}/vote")]
    public ActionResult<ApiResponse> Vote(int pauseId, [FromBody] PauseVoteRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _vacationPauseService.Vote(pauseId, request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("active")]
    public ActionResult<ApiResponse<List<VacationPauseResponse>>> GetActivePauses()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _vacationPauseService.GetActivePauses(member.RoomId);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
