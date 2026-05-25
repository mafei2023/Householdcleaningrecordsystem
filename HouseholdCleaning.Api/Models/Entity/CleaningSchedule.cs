using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("cleaning_schedules")]
public class CleaningSchedule
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "schedule_date")]
    public DateTime ScheduleDate { get; set; }

    [SugarColumn(ColumnName = "period", ColumnDataType = "varchar(50)")]
    public PeriodType Period { get; set; } = PeriodType.ALL_DAY;

    [SugarColumn(ColumnName = "assigned_member_id")]
    public int AssignedMemberId { get; set; }

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public ScheduleStatus Status { get; set; } = ScheduleStatus.PENDING;

    [SugarColumn(ColumnName = "is_backlog")]
    public bool IsBacklog { get; set; }

    [SugarColumn(ColumnName = "original_schedule_date", IsNullable = true)]
    public DateTime? OriginalScheduleDate { get; set; }

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }

    [Navigate(NavigateType.OneToMany, nameof(CleaningScheduleItem.ScheduleId))]
    public List<CleaningScheduleItem> Items { get; set; } = new();
}
