using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HouseholdCleaning.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class SkipAuthAttribute : Attribute
{
}

public class AuthFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Skip authentication for actions decorated with [SkipAuth]
        if (context.ActionDescriptor.EndpointMetadata.Any(em => em is SkipAuthAttribute))
        {
            await next();
            return;
        }

        // Read Authorization header
        var authHeader = context.HttpContext.Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader))
        {
            context.Result = new UnauthorizedObjectResult(ApiResponse.Fail("Unauthorized"));
            return;
        }

        // Expect format: "Bearer {roomCode}:{userToken}"
        if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new UnauthorizedObjectResult(ApiResponse.Fail("Unauthorized"));
            return;
        }

        var token = authHeader["Bearer ".Length..].Trim();
        var parts = token.Split(':', 2);
        if (parts.Length != 2)
        {
            context.Result = new UnauthorizedObjectResult(ApiResponse.Fail("Unauthorized"));
            return;
        }

        var roomCode = parts[0];
        var userToken = parts[1];

        // Resolve RoomService from DI
        var roomService = context.HttpContext.RequestServices.GetRequiredService<RoomService>();

        // Validate token
        var member = roomService.VerifyToken(roomCode, userToken);
        if (member == null)
        {
            context.Result = new UnauthorizedObjectResult(ApiResponse.Fail("Unauthorized"));
            return;
        }

        // Store validated member and roomCode in HttpContext.Items
        context.HttpContext.Items["Member"] = member;
        context.HttpContext.Items["RoomCode"] = roomCode;

        await next();
    }
}
