using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScheduleController : ControllerBase
{
    private readonly ScheduleService _scheduleService;

    public ScheduleController(ScheduleService scheduleService)
    {
        _scheduleService = scheduleService;
    }

    [HttpGet("today")]
    public ActionResult<ApiResponse<TodayScheduleResponse>> GetTodaySchedule()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleService.GetTodaySchedule(member.RoomId, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{scheduleId}/items/{itemId}/submit")]
    public ActionResult<ApiResponse> SubmitItem(int scheduleId, int itemId, [FromBody] SubmitItemRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        request.ScheduleId = scheduleId;
        request.ItemId = itemId;
        var result = _scheduleService.SubmitItem(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{scheduleId}/submit-all")]
    public ActionResult<ApiResponse> SubmitAll(int scheduleId, [FromBody] SubmitAllRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        request.ScheduleId = scheduleId;
        var result = _scheduleService.SubmitAll(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("items/{itemId}/audit")]
    public ActionResult<ApiResponse> AuditItem(int itemId, [FromBody] AuditItemRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleService.AuditItem(itemId, request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("{scheduleId}/audit-all")]
    public ActionResult<ApiResponse> AuditAll(int scheduleId, [FromBody] AuditItemRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleService.AuditAll(scheduleId, request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpGet("calendar")]
    public ActionResult<ApiResponse<CalendarResponse>> GetCalendar([FromQuery] int year, [FromQuery] int month)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _scheduleService.GetCalendar(member.RoomId, year, month);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
