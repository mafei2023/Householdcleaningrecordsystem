using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class TemplateService
{
    private readonly ISqlSugarClient _db;
    private readonly ConfigChangeService _configChangeService;

    public TemplateService(ISqlSugarClient db, ConfigChangeService configChangeService)
    {
        _db = db;
        _configChangeService = configChangeService;
    }

    /// <summary>
    /// Add templates. On a cleaning day, if proposer is NOT the assigned cleaner, requires
    /// all member votes AND cleaner audit approval via config change voting.
    /// On a non-cleaning day, uses standard config change voting for all members.
    /// </summary>
    public ApiResponse AddTemplates(AddTemplateRequest request, int proposerId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.Status != RoomStatus.ACTIVE)
                return ApiResponse.Fail("Room is not active.");

            if (request.Names == null || request.Names.Count == 0)
                return ApiResponse.Fail("At least one template name is required.");

            // Check if today is a cleaning day
            var localToday = DateTime.Today;
            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTodayEnd = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            var todaySchedule = _db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == room.Id
                    && s.ScheduleDate >= utcTodayStart
                    && s.ScheduleDate < utcTodayEnd)
                .First();

            bool isCleaningDay = todaySchedule != null;
            bool proposerIsCleaner = isCleaningDay && todaySchedule!.AssignedMemberId == proposerId;

            if (isCleaningDay && !proposerIsCleaner)
            {
                // Cleaning day, proposer is NOT the cleaner — requires all member votes + cleaner audit
                // Create config change vote for ADD_TEMPLATE with additional audit requirement
                foreach (var name in request.Names)
                {
                    var changeDetail = new { name, requiresCleanerAudit = true };
                    var configRequest = new ConfigChangeRequest
                    {
                        RoomCode = request.RoomCode,
                        UserToken = request.UserToken,
                        ChangeType = ChangeType.ADD_TEMPLATE.ToString(),
                        ChangeDetail = changeDetail
                    };

                    var result = _configChangeService.ProposeChange(configRequest, proposerId);
                    if (!result.Success)
                        return result;
                }

                return ApiResponse.Ok("Template addition proposed for voting (requires cleaner audit).");
            }
            else
            {
                // Non-cleaning day or proposer is the cleaner: standard config change vote
                foreach (var name in request.Names)
                {
                    var changeDetail = new { name };
                    var configRequest = new ConfigChangeRequest
                    {
                        RoomCode = request.RoomCode,
                        UserToken = request.UserToken,
                        ChangeType = ChangeType.ADD_TEMPLATE.ToString(),
                        ChangeDetail = changeDetail
                    };

                    var result = _configChangeService.ProposeChange(configRequest, proposerId);
                    if (!result.Success)
                        return result;
                }

                return ApiResponse.Ok("Template addition proposed for voting.");
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to add templates: {ex.Message}");
        }
    }

    /// <summary>
    /// Get all templates for a room.
    /// </summary>
    public ApiResponse<List<TemplateResponse>> GetTemplates(int roomId)
    {
        try
        {
            var templates = _db.Queryable<CleanItemTemplate>()
                .Where(t => t.RoomId == roomId)
                .OrderBy(t => t.CreatedAt)
                .ToList();

            var result = templates.Select(t => new TemplateResponse
            {
                Id = t.Id,
                Name = t.Name,
                IsActive = t.IsActive,
                CreatedAt = t.CreatedAt
            }).ToList();

            return ApiResponse<List<TemplateResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TemplateResponse>>.Fail($"Failed to get templates: {ex.Message}");
        }
    }
}
