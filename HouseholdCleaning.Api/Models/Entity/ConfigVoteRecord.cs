using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("config_vote_records")]
public class ConfigVoteRecord
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "vote_id")]
    public int VoteId { get; set; }

    [SugarColumn(ColumnName = "voter_id")]
    public int VoterId { get; set; }

    [SugarColumn(ColumnName = "vote", ColumnDataType = "varchar(50)", IsNullable = true)]
    public VoteType? Vote { get; set; }

    [SugarColumn(ColumnName = "voted_at", IsNullable = true)]
    public DateTime? VotedAt { get; set; }
}
