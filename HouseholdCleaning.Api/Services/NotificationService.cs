using System.Text;
using System.Text.Json;
using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class NotificationService
{
    private readonly ISqlSugarClient _db;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public NotificationService(ISqlSugarClient db, IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Create a notification for a specific member.
    /// DB insert happens synchronously; external push is fire-and-forget.
    /// </summary>
    public void CreateNotification(int roomId, int recipientMemberId, NotificationType type, string title, string content)
    {
        try
        {
            var notification = new Notification
            {
                RoomId = roomId,
                RecipientMemberId = recipientMemberId,
                Type = type,
                Title = title,
                Content = content,
                IsRead = false,
                IsPushedExternal = false,
                CreatedAt = DateTime.UtcNow
            };

            _db.Insertable(notification).ExecuteCommand();

            // Fire-and-forget external push
            _ = PushExternalAsync(title, content);
        }
        catch
        {
            // Swallow — notification creation should not fail the calling operation
        }
    }

    /// <summary>
    /// Create notifications for ALL active members in a room, optionally excluding one.
    /// DB insert happens synchronously; external push is fire-and-forget.
    /// </summary>
    public void CreateRoomNotifications(int roomId, NotificationType type, string title, string content, int? excludeMemberId = null)
    {
        try
        {
            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == roomId && m.IsActive)
                .ToList();

            if (excludeMemberId.HasValue)
            {
                activeMembers = activeMembers.Where(m => m.Id != excludeMemberId.Value).ToList();
            }

            if (activeMembers.Count == 0)
                return;

            var now = DateTime.UtcNow;
            var notifications = activeMembers.Select(m => new Notification
            {
                RoomId = roomId,
                RecipientMemberId = m.Id,
                Type = type,
                Title = title,
                Content = content,
                IsRead = false,
                IsPushedExternal = false,
                CreatedAt = now
            }).ToList();

            _db.Insertable(notifications).ExecuteCommand();

            // Fire-and-forget external push (only once per batch, not per member)
            _ = PushExternalAsync(title, content);
        }
        catch
        {
            // Swallow
        }
    }

    /// <summary>
    /// Get paginated list of notifications for a member, ordered by created_at descending.
    /// Includes unread count.
    /// </summary>
    public ApiResponse<NotificationListResponse> GetNotifications(int roomId, int memberId, int page, int pageSize)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            int total = _db.Queryable<Notification>()
                .Count(n => n.RoomId == roomId
                    && (n.RecipientMemberId == null || n.RecipientMemberId == memberId));

            int unreadCount = _db.Queryable<Notification>()
                .Count(n => n.RoomId == roomId
                    && (n.RecipientMemberId == null || n.RecipientMemberId == memberId)
                    && !n.IsRead);

            var notifications = _db.Queryable<Notification>()
                .Where(n => n.RoomId == roomId
                    && (n.RecipientMemberId == null || n.RecipientMemberId == memberId))
                .OrderBy(n => n.CreatedAt, OrderByType.Desc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var items = notifications.Select(n => new NotificationResponse
            {
                Id = n.Id,
                Type = n.Type.ToString(),
                Title = n.Title,
                Content = n.Content ?? "",
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToList();

            return ApiResponse<NotificationListResponse>.Ok(new NotificationListResponse
            {
                Total = total,
                UnreadCount = unreadCount,
                Items = items
            });
        }
        catch (Exception ex)
        {
            return ApiResponse<NotificationListResponse>.Fail($"Failed to get notifications: {ex.Message}");
        }
    }

    /// <summary>
    /// Mark a notification as read.
    /// </summary>
    public ApiResponse MarkRead(int notificationId, int memberId)
    {
        try
        {
            var notification = _db.Queryable<Notification>().InSingle(notificationId);
            if (notification == null)
                return ApiResponse.Fail("Notification not found.");

            if (notification.RecipientMemberId.HasValue && notification.RecipientMemberId.Value != memberId)
                return ApiResponse.Fail("This notification does not belong to you.");

            if (notification.IsRead)
                return ApiResponse.Ok("Already marked as read.");

            notification.IsRead = true;
            _db.Updateable(notification).ExecuteCommand();

            return ApiResponse.Ok("Notification marked as read.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to mark notification as read: {ex.Message}");
        }
    }

    /// <summary>
    /// Push notification to external service via HTTP POST.
    /// Reads the push URL from IConfiguration (PushApi:Url).
    /// Updates the notification's is_pushed_external flag on success.
    /// This is intended for fire-and-forget usage.
    /// </summary>
    public async Task PushExternal(string title, string content)
    {
        await PushExternalAsync(title, content);
    }

    // ==================== Private Helpers ====================

    private async Task PushExternalAsync(string title, string content)
    {
        try
        {
            var pushUrl = _configuration["PushApi:Url"];
            if (string.IsNullOrEmpty(pushUrl))
                return;

            var httpClient = _httpClientFactory.CreateClient();

            var payload = new { title, content };
            var jsonPayload = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(pushUrl, httpContent);

            if (response.IsSuccessStatusCode)
            {
                // Update notifications: mark most recent un-pushed notifications as pushed
                try
                {
                    await _db.Updateable<Notification>()
                        .SetColumns(it => new Notification { IsPushedExternal = true })
                        .Where(it => !it.IsPushedExternal)
                        .ExecuteCommandAsync();
                }
                catch
                {
                    // Swallow — the notification was already created
                }
            }
        }
        catch
        {
            // Swallow — push failure should not affect the core operation
        }
    }
}
