using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("cleaning_schedule_items")]
public class CleaningScheduleItem
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "schedule_id")]
    public int ScheduleId { get; set; }

    [SugarColumn(ColumnName = "item_name")]
    public string ItemName { get; set; } = default!;

    [SugarColumn(ColumnName = "source", ColumnDataType = "varchar(50)")]
    public ItemSource Source { get; set; }

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public ItemStatus Status { get; set; } = ItemStatus.PENDING;

    [SugarColumn(ColumnName = "submitted_at", IsNullable = true)]
    public DateTime? SubmittedAt { get; set; }

    [SugarColumn(ColumnName = "approved_by", IsNullable = true)]
    public int? ApprovedBy { get; set; }

    [SugarColumn(ColumnName = "rejected_reason", IsNullable = true)]
    public string? RejectedReason { get; set; }

    [SugarColumn(IsEnableUpdateVersionValidation = true)]
    public int Version { get; set; }
}
