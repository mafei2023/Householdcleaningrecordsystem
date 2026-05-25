using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("schedule_requests")]
public class ScheduleRequest
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "requester_id")]
    public int RequesterId { get; set; }

    [SugarColumn(ColumnName = "request_type", ColumnDataType = "varchar(50)")]
    public RequestType RequestType { get; set; }

    [SugarColumn(ColumnName = "original_schedule_id", IsNullable = true)]
    public int? OriginalScheduleId { get; set; }

    [SugarColumn(ColumnName = "target_date", IsNullable = true)]
    public DateTime? TargetDate { get; set; }

    [SugarColumn(ColumnName = "target_member_id", IsNullable = true)]
    public int? TargetMemberId { get; set; }

    [SugarColumn(ColumnName = "reason", IsNullable = true)]
    public string? Reason { get; set; }

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public RequestStatus Status { get; set; } = RequestStatus.PENDING;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }

    [SugarColumn(ColumnName = "decided_at", IsNullable = true)]
    public DateTime? DecidedAt { get; set; }

    [Navigate(NavigateType.OneToMany, nameof(RequestVote.RequestId))]
    public List<RequestVote> Votes { get; set; } = new();
}
