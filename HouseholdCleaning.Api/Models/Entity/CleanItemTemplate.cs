using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("clean_item_templates")]
public class CleanItemTemplate
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "name")]
    public string Name { get; set; } = default!;

    [SugarColumn(ColumnName = "type")]
    public string Type { get; set; } = "PERMANENT";

    [SugarColumn(ColumnName = "is_active")]
    public bool IsActive { get; set; } = true;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }
}
