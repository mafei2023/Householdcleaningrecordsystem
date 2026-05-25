using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdCleaning.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TemplateController : ControllerBase
{
    private readonly TemplateService _templateService;

    public TemplateController(TemplateService templateService)
    {
        _templateService = templateService;
    }

    [HttpGet]
    public ActionResult<ApiResponse<List<TemplateResponse>>> GetTemplates()
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _templateService.GetTemplates(member.RoomId);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost]
    public ActionResult<ApiResponse> AddTemplates([FromBody] AddTemplateRequest request)
    {
        var member = (RoomMember)HttpContext.Items["Member"]!;
        var result = _templateService.AddTemplates(request, member.Id);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
