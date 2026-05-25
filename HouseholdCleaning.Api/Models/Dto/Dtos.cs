namespace HouseholdCleaning.Api.Models.Dto;

// ==================== Unified Response Wrapper ====================

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ApiResponse<T> Ok(T data, string message = "success") => new() { Success = true, Data = data, Message = message };
    public static ApiResponse<T> Fail(string message) => new() { Success = false, Message = message };
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Ok(string message = "success") => new() { Success = true, Message = message };
    public new static ApiResponse Fail(string message) => new() { Success = false, Message = message };
}

// ==================== Room DTOs ====================

public class JoinRoomRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string? UserToken { get; set; }
    public string? DisplayName { get; set; }
}

public class JoinRoomResponse
{
    public int RoomId { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string RoomAlias { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsCreator { get; set; }
    public List<MemberInfo> Members { get; set; } = new();
}

public class MemberInfo
{
    public int MemberId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int JoinOrder { get; set; }
    public bool HasPassword { get; set; }
}

public class SelectIdentityRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string? Password { get; set; }
    public string? UserToken { get; set; }
}

public class SetupRoomRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public int CleanIntervalDays { get; set; }
    public string TimeGranularity { get; set; } = string.Empty;
    public string DeadlineTime { get; set; } = string.Empty; // HH:mm
    public int MaxDeferDays { get; set; }
    public List<string> Templates { get; set; } = new();
    public string? RoomPassword { get; set; }
    public string? RoomAlias { get; set; }
}

public class CreateCompleteRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
}

public class KickMemberRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public int TargetMemberId { get; set; }
}

public class RoomInfoResponse
{
    public int Id { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string RoomAlias { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int CleanIntervalDays { get; set; }
    public string TimeGranularity { get; set; } = string.Empty;
    public string DeadlineTime { get; set; } = string.Empty;
    public int MaxDeferDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MemberCount { get; set; }
    public int ActiveMemberCount { get; set; }
}

// ==================== Schedule DTOs ====================

public class TodayScheduleResponse
{
    public int ScheduleId { get; set; }
    public string ScheduleDate { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsBacklog { get; set; }
    public MemberInfo? AssignedMember { get; set; }
    public List<ScheduleItemResponse> Items { get; set; } = new();
    public bool CanAudit { get; set; }
}

public class ScheduleItemResponse
{
    public int ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? SubmittedAt { get; set; }
    public string? ApprovedByName { get; set; }
    public string? RejectedReason { get; set; }
}

public class SubmitItemRequest
{
    public string UserToken { get; set; } = string.Empty;
    public int ScheduleId { get; set; }
    public int ItemId { get; set; }
}

public class SubmitAllRequest
{
    public string UserToken { get; set; } = string.Empty;
    public int ScheduleId { get; set; }
}

public class AuditItemRequest
{
    public string UserToken { get; set; } = string.Empty;
    public bool Approved { get; set; }
    public string? Reason { get; set; }
}

public class CalendarDayResponse
{
    public string Date { get; set; } = string.Empty;
    public int? ScheduleId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string AssignedMemberName { get; set; } = string.Empty;
    public bool IsBacklog { get; set; }
    public bool HasPause { get; set; }
    public int ItemCount { get; set; }
    public int CompletedCount { get; set; }
}

// ==================== Request DTOs ====================

public class CreateScheduleRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public int? OriginalScheduleId { get; set; }
    public string? TargetDate { get; set; }
    public int? TargetMemberId { get; set; }
    public string? Reason { get; set; }
}

public class VoteRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string Vote { get; set; } = string.Empty; // AGREE/DISAGREE
}

public class ScheduleRequestResponse
{
    public int Id { get; set; }
    public string RequestType { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string? OriginalScheduleDate { get; set; }
    public string? TargetDate { get; set; }
    public string? TargetMemberName { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<VoteInfo> Votes { get; set; } = new();
}

public class VoteInfo
{
    public string VoterName { get; set; } = string.Empty;
    public string Vote { get; set; } = string.Empty;
    public DateTime VotedAt { get; set; }
}

// ==================== Pause DTOs ====================

public class CreatePauseRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
}

public class PauseVoteRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string Vote { get; set; } = string.Empty;
}

public class VacationPauseResponse
{
    public int Id { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string RequesterName { get; set; } = string.Empty;
    public List<VoteInfo> Votes { get; set; } = new();
}

// ==================== Config Change DTOs ====================

public class ConfigChangeRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public object? ChangeDetail { get; set; }
}

public class ConfigVoteRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public string Vote { get; set; } = string.Empty;
}

public class ConfigChangeResponse
{
    public int Id { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public object? ChangeDetail { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ProposerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<VoteInfo> Votes { get; set; } = new();
}

// ==================== Notification DTOs ====================

public class NotificationResponse
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationListResponse
{
    public int Total { get; set; }
    public int UnreadCount { get; set; }
    public List<NotificationResponse> Items { get; set; } = new();
}

// ==================== Statistics DTOs ====================

public class MemberStatsResponse
{
    public int MemberId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int TotalCompleted { get; set; }
    public int TotalViolations { get; set; }
    public int TotalAuditCount { get; set; }
    public int TotalRejectedCount { get; set; }
    public int TotalLeaveCount { get; set; }
}

public class RoomStatsResponse
{
    public int TotalScheduleDays { get; set; }
    public int TotalViolations { get; set; }
    public int TotalCompleted { get; set; }
    public List<ItemStatInfo> ItemStats { get; set; } = new();
}

public class ItemStatInfo
{
    public string ItemName { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int TotalCompleted { get; set; }
    public double CompletionRate { get; set; }
}

public class CalendarResponse
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<CalendarDayResponse> Days { get; set; } = new();
}

// ==================== Template DTOs ====================

public class AddTemplateRequest
{
    public string RoomCode { get; set; } = string.Empty;
    public string UserToken { get; set; } = string.Empty;
    public List<string> Names { get; set; } = new();
}

public class TemplateResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
