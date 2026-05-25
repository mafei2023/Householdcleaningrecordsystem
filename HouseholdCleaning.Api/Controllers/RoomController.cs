using HouseholdCleaning.Api.Filters;
using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomController : ControllerBase
{
    private readonly RoomService _roomService;

    public RoomController(RoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpPost("join")]
    [SkipAuth]
    public ActionResult<ApiResponse<JoinRoomResponse>> JoinRoom([FromBody] JoinRoomRequest request)
    {
        var result = _roomService.JoinRoom(request);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("select-identity")]
    [SkipAuth]
    public ActionResult<ApiResponse<JoinRoomResponse>> SelectIdentity([FromBody] SelectIdentityRequest request)
    {
        var result = _roomService.SelectIdentity(request);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("setup")]
    public ActionResult<ApiResponse> SetupRoom([FromBody] SetupRoomRequest request)
    {
        var result = _roomService.SetupRoom(request);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("complete")]
    public ActionResult<ApiResponse> CompleteCreation([FromBody] CreateCompleteRequest request)
    {
        var result = _roomService.CompleteCreation(request);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("kick")]
    public ActionResult<ApiResponse> KickMember([FromBody] KickMemberRequest request)
    {
        var result = _roomService.KickMember(request);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("{roomCode}/info")]
    public ActionResult<ApiResponse<RoomInfoResponse>> GetRoomInfo(string roomCode)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _roomService.GetRoomInfo(roomCode, member.UserToken);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("leave")]
    public ActionResult<ApiResponse> LeaveRoom()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var roomCode = (string)HttpContext.Items["RoomCode"]!;
        var result = _roomService.LeaveRoom(roomCode, member.Id);
        if (result.Success)
            return Ok(result);
        return BadRequest(result);
    }
}
