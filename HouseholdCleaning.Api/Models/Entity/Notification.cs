using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("notifications")]
public class Notification
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "recipient_member_id", IsNullable = true)]
    public int? RecipientMemberId { get; set; }

    [SugarColumn(ColumnName = "type", ColumnDataType = "varchar(50)")]
    public NotificationType Type { get; set; }

    [SugarColumn(ColumnName = "title")]
    public string Title { get; set; } = default!;

    [SugarColumn(ColumnName = "content", IsNullable = true)]
    public string? Content { get; set; }

    [SugarColumn(ColumnName = "is_read")]
    public bool IsRead { get; set; }

    [SugarColumn(ColumnName = "is_pushed_external")]
    public bool IsPushedExternal { get; set; }

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }
}
