using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("member_statistics")]
public class MemberStatistic
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "member_id")]
    public int MemberId { get; set; }

    [SugarColumn(ColumnName = "total_completed")]
    public int TotalCompleted { get; set; }

    [SugarColumn(ColumnName = "total_violations")]
    public int TotalViolations { get; set; }

    [SugarColumn(ColumnName = "total_audit_count")]
    public int TotalAuditCount { get; set; }

    [SugarColumn(ColumnName = "total_rejected_count")]
    public int TotalRejectedCount { get; set; }

    [SugarColumn(ColumnName = "total_leave_count")]
    public int TotalLeaveCount { get; set; }

    [SugarColumn(ColumnName = "updated_at")]
    public DateTime UpdatedAt { get; set; }
}
