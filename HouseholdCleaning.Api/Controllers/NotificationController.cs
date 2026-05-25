using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationController : ControllerBase
{
    private readonly NotificationService _notificationService;

    public NotificationController(NotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public ActionResult<ApiResponse<NotificationListResponse>> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _notificationService.GetNotifications(member.RoomId, member.Id, page, pageSize);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPut("{id}/read")]
    public ActionResult<ApiResponse> MarkRead(int id)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _notificationService.MarkRead(id, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
