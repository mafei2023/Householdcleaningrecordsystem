using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Models.Entity;

[SugarTable("room_members")]
public class RoomMember
{
    [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
    public int Id { get; set; }

    [SugarColumn(ColumnName = "room_id")]
    public int RoomId { get; set; }

    [SugarColumn(ColumnName = "user_token")]
    public string UserToken { get; set; } = default!;

    [SugarColumn(ColumnName = "display_name")]
    public string DisplayName { get; set; } = default!;

    [SugarColumn(ColumnName = "password_hash", IsNullable = true)]
    public string? PasswordHash { get; set; }

    [SugarColumn(ColumnName = "role", ColumnDataType = "varchar(50)")]
    public MemberRole Role { get; set; }

    [SugarColumn(ColumnName = "join_order")]
    public int JoinOrder { get; set; }

    [SugarColumn(ColumnName = "is_active")]
    public bool IsActive { get; set; } = true;

    [SugarColumn(ColumnName = "created_at")]
    public DateTime CreatedAt { get; set; }
}
