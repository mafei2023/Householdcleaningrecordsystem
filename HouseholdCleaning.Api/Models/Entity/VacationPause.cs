using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("vacation_pauses")]
public class VacationPause
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "start_date")]
    public DateTime StartDate { get; set; }

    [SugarColumn(ColumnName = "end_date")]
    public DateTime EndDate { get; set; }

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public PauseStatus Status { get; set; } = PauseStatus.PENDING;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }

    [Navigate(NavigateType.OneToMany, nameof(PauseVote.PauseId))]
    public List<PauseVote> Votes { get; set; } = new();
}
