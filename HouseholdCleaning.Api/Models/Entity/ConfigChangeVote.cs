using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("config_change_votes")]
public class ConfigChangeVote
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "proposer_id")]
    public int ProposerId { get; set; }

    [SugarColumn(ColumnName = "change_type", ColumnDataType = "varchar(50)")]
    public ChangeType ChangeType { get; set; }

    [SugarColumn(ColumnName = "change_detail")]
    public string ChangeDetail { get; set; } = default!;

    [SugarColumn(ColumnName = "status", ColumnDataType = "varchar(50)")]
    public ConfigChangeStatus Status { get; set; } = ConfigChangeStatus.PENDING;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }

    [Navigate(NavigateType.OneToMany, nameof(ConfigVoteRecord.VoteId))]
    public List<ConfigVoteRecord> VoteRecords { get; set; } = new();
}
