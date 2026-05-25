using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class StatisticsService
{
    private readonly ISqlSugarClient _db;

    public StatisticsService(ISqlSugarClient db)
    {
        _db = db;
    }

    /// <summary>
    /// Get statistics for a specific member in a room.
    /// </summary>
    public ApiResponse<MemberStatsResponse> GetMemberStats(int roomId, int memberId)
    {
        try
        {
            var stats = _db.Queryable<MemberStatistic>()
                .First(s => s.RoomId == roomId && s.MemberId == memberId);

            var member = _db.Queryable<RoomMember>().InSingle(memberId);

            if (stats == null)
            {
                // Return zero stats if not found
                return ApiResponse<MemberStatsResponse>.Ok(new MemberStatsResponse
                {
                    MemberId = memberId,
                    DisplayName = member?.DisplayName ?? "Unknown",
                    TotalCompleted = 0,
                    TotalViolations = 0,
                    TotalAuditCount = 0,
                    TotalRejectedCount = 0,
                    TotalLeaveCount = 0
                });
            }

            return ApiResponse<MemberStatsResponse>.Ok(new MemberStatsResponse
            {
                MemberId = stats.MemberId,
                DisplayName = member?.DisplayName ?? "Unknown",
                TotalCompleted = stats.TotalCompleted,
                TotalViolations = stats.TotalViolations,
                TotalAuditCount = stats.TotalAuditCount,
                TotalRejectedCount = stats.TotalRejectedCount,
                TotalLeaveCount = stats.TotalLeaveCount
            });
        }
        catch (Exception ex)
        {
            return ApiResponse<MemberStatsResponse>.Fail($"Failed to get member stats: {ex.Message}");
        }
    }

    /// <summary>
    /// Get aggregated room statistics.
    /// </summary>
    public ApiResponse<RoomStatsResponse> GetRoomStats(int roomId)
    {
        try
        {
            // Aggregate all member stats
            var allStats = _db.Queryable<MemberStatistic>()
                .Where(s => s.RoomId == roomId)
                .ToList();

            int totalViolations = allStats.Sum(s => s.TotalViolations);
            int totalCompleted = allStats.Sum(s => s.TotalCompleted);

            // Total schedule days for this room
            int totalScheduleDays = _db.Queryable<CleaningSchedule>()
                .Count(s => s.RoomId == roomId && !s.IsBacklog);

            // Per-item completion statistics
            var itemStats = GetItemStatistics(roomId);

            return ApiResponse<RoomStatsResponse>.Ok(new RoomStatsResponse
            {
                TotalScheduleDays = totalScheduleDays,
                TotalViolations = totalViolations,
                TotalCompleted = totalCompleted,
                ItemStats = itemStats
            });
        }
        catch (Exception ex)
        {
            return ApiResponse<RoomStatsResponse>.Fail($"Failed to get room stats: {ex.Message}");
        }
    }

    /// <summary>
    /// Get statistics for all members in a room.
    /// </summary>
    public ApiResponse<List<MemberStatsResponse>> GetMemberStatsList(int roomId)
    {
        try
        {
            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == roomId && m.IsActive)
                .ToList();

            var memberIds = activeMembers.Select(m => m.Id).ToList();

            var allStats = _db.Queryable<MemberStatistic>()
                .Where(s => s.RoomId == roomId)
                .ToList();

            var statsDict = allStats.ToDictionary(s => s.MemberId);

            var result = activeMembers.Select(m =>
            {
                if (statsDict.TryGetValue(m.Id, out var stats))
                {
                    return new MemberStatsResponse
                    {
                        MemberId = m.Id,
                        DisplayName = m.DisplayName,
                        TotalCompleted = stats.TotalCompleted,
                        TotalViolations = stats.TotalViolations,
                        TotalAuditCount = stats.TotalAuditCount,
                        TotalRejectedCount = stats.TotalRejectedCount,
                        TotalLeaveCount = stats.TotalLeaveCount
                    };
                }

                return new MemberStatsResponse
                {
                    MemberId = m.Id,
                    DisplayName = m.DisplayName,
                    TotalCompleted = 0,
                    TotalViolations = 0,
                    TotalAuditCount = 0,
                    TotalRejectedCount = 0,
                    TotalLeaveCount = 0
                };
            }).ToList();

            return ApiResponse<List<MemberStatsResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<MemberStatsResponse>>.Fail($"Failed to get member stats list: {ex.Message}");
        }
    }

    // ==================== Private Helpers ====================

    /// <summary>
    /// Calculate per-item completion statistics for the room.
    /// </summary>
    private List<ItemStatInfo> GetItemStatistics(int roomId)
    {
        var result = new List<ItemStatInfo>();

        try
        {
            // Get all schedule items grouped by item name (excluding backlog items)
            // This is a simplified approach; in production you'd want optimized queries

            var schedules = _db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == roomId)
                .Select(s => s.Id)
                .ToList();

            if (schedules.Count == 0)
                return result;

            var allItems = _db.Queryable<CleaningScheduleItem>()
                .Where(i => i.Source == ItemSource.PERMANENT)
                .Where(i => schedules.Contains(i.ScheduleId))
                .ToList();

            var groupedItems = allItems.GroupBy(i => i.ItemName);

            foreach (var group in groupedItems)
            {
                int totalAssigned = group.Count();
                int totalCompleted = group.Count(i => i.Status == ItemStatus.APPROVED);
                double completionRate = totalAssigned > 0 ? (double)totalCompleted / totalAssigned : 0;

                result.Add(new ItemStatInfo
                {
                    ItemName = group.Key,
                    TotalAssigned = totalAssigned,
                    TotalCompleted = totalCompleted,
                    CompletionRate = Math.Round(completionRate, 2)
                });
            }
        }
        catch
        {
            // Return empty list if query fails
        }

        return result;
    }
}
