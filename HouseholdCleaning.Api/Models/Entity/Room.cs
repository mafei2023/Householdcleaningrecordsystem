using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("rooms")]
public class Room
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_code")]
    public string RoomCode { get; set; } = default!;

    [SugarColumn(ColumnName = "room_alias", IsNullable = true)]
    public string? RoomAlias { get; set; }

    [SugarColumn(ColumnName = "password_hash", IsNullable = true)]
    public string? PasswordHash { get; set; }

    [SugarColumn(ColumnName = "creator_token")]
    public string CreatorToken { get; set; } = default!;

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public RoomStatus Status { get; set; }

    [SugarColumn(ColumnName = "clean_interval_days")]
    public int CleanIntervalDays { get; set; } = 1;

    [SugarColumn(ColumnName = "time_granularity", ColumnDataType = "varchar(50)")]
    public TimeGranularity TimeGranularity { get; set; } = TimeGranularity.DAY;

    [SugarColumn(ColumnName = "deadline_time", ColumnDataType = "time")]
    public TimeSpan DeadlineTime { get; set; }

    [SugarColumn(ColumnName = "max_defer_days")]
    public int MaxDeferDays { get; set; } = 30;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }

    [SugarColumn(ColumnName = "updated_at")]
    public DateTime UpdatedAt { get; set; }

    [SugarColumn(IsEnableUpdateVersionValidation = true)]
    public int Version { get; set; }

    [Navigate(NavigateType.OneToMany, nameof(RoomMember.RoomId))]
    public List<RoomMember> Members { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(CleaningSchedule.RoomId))]
    public List<CleaningSchedule> Schedules { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(CleanItemTemplate.RoomId))]
    public List<CleanItemTemplate> Templates { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(ScheduleRequest.RoomId))]
    public List<ScheduleRequest> ScheduleRequests { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(VacationPause.RoomId))]
    public List<VacationPause> VacationPauses { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(ConfigChangeVote.RoomId))]
    public List<ConfigChangeVote> ConfigChangeVotes { get; set; } = new();

    [Navigate(NavigateType.OneToMany, nameof(Notification.RoomId))]
    public List<Notification> Notifications { get; set; } = new();
}
