using System.Text.Json;
using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class ConfigChangeService
{
    private readonly ISqlSugarClient _db;
    private readonly NotificationService _notificationService;

    public ConfigChangeService(ISqlSugarClient db, NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    /// <summary>
    /// Propose a configuration change. Generates vote records for all active members except the proposer.
    /// </summary>
    public ApiResponse ProposeChange(ConfigChangeRequest request, int proposerId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.Status != RoomStatus.ACTIVE)
                return ApiResponse.Fail("Room is not active.");

            var changeType = Enum.Parse<ChangeType>(request.ChangeType);

            // Serialize change detail as JSON string
            var changeDetailJson = request.ChangeDetail != null
                ? JsonSerializer.Serialize(request.ChangeDetail)
                : "{}";

            // Validate change detail based on type
            var validationError = ValidateChangeDetail(changeType, changeDetailJson);
            if (validationError != null)
                return ApiResponse.Fail(validationError);

            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == room.Id && m.IsActive)
                .ToList();

            _db.Ado.BeginTran();

            try
            {
                var configVote = new ConfigChangeVote
                {
                    RoomId = room.Id,
                    ProposerId = proposerId,
                    ChangeType = changeType,
                    ChangeDetail = changeDetailJson,
                    Status = ConfigChangeStatus.PENDING,
                    CreatedAt = DateTime.UtcNow
                };

                long voteId = _db.Insertable(configVote).ExecuteReturnSnowflakeId();
                configVote.Id = (int)voteId;

                // Generate vote records for all active members except proposer
                var voteRecords = activeMembers
                    .Where(m => m.Id != proposerId)
                    .Select(m => new ConfigVoteRecord
                    {
                        VoteId = configVote.Id,
                        VoterId = m.Id
                    })
                    .ToList();

                if (voteRecords.Count > 0)
                {
                    _db.Insertable(voteRecords).ExecuteCommand();
                }
                else
                {
                    // Only one member — auto-approve
                    ApplyChange(configVote, room);
                }

                _db.Ado.CommitTran();

                // Send notifications to voters
                var proposerName = activeMembers.FirstOrDefault(m => m.Id == proposerId)?.DisplayName ?? "A member";
                var voterIds = voteRecords.Select(v => v.VoterId).ToList();

                foreach (var voterId in voterIds)
                {
                    _notificationService.CreateNotification(room.Id, voterId,
                        NotificationType.PERM_TASK_VOTE,
                        "New Configuration Change Proposal",
                        $"{proposerName} has proposed a configuration change: {changeType}. Please vote.");
                }

                return ApiResponse.Ok("Change proposed. Votes generated.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to propose change: {ex.Message}");
        }
    }

    /// <summary>
    /// Vote on a configuration change proposal.
    /// </summary>
    public ApiResponse Vote(int voteId, ConfigVoteRequest request, int voterId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            var configVote = _db.Queryable<ConfigChangeVote>().InSingle(voteId);
            if (configVote == null || configVote.RoomId != room.Id)
                return ApiResponse.Fail("Config change proposal not found.");

            if (configVote.Status != ConfigChangeStatus.PENDING)
                return ApiResponse.Fail("This proposal is no longer pending.");

            var voteRecord = _db.Queryable<ConfigVoteRecord>()
                .First(v => v.VoteId == voteId && v.VoterId == voterId);

            if (voteRecord == null)
                return ApiResponse.Fail("You are not authorized to vote on this proposal.");

            if (voteRecord.Vote.HasValue && voteRecord.VotedAt.HasValue)
                return ApiResponse.Fail("You have already voted on this proposal.");

            var voteType = Enum.Parse<VoteType>(request.Vote);

            voteRecord.Vote = voteType;
            voteRecord.VotedAt = DateTime.UtcNow;

            _db.Updateable(voteRecord).ExecuteCommand();

            // Check if all votes are in
            var allVoteRecords = _db.Queryable<ConfigVoteRecord>()
                .Where(v => v.VoteId == voteId)
                .ToList();

            bool allVoted = allVoteRecords.All(v => v.Vote.HasValue);

            if (allVoted)
            {
                var allAgree = allVoteRecords.All(v => v.Vote == VoteType.AGREE);
                var anyDisagree = allVoteRecords.Any(v => v.Vote == VoteType.DISAGREE || v.Vote == VoteType.TIMEOUT);

                if (allAgree)
                {
                    ApplyChange(configVote, room);

                    _notificationService.CreateRoomNotifications(room.Id,
                        NotificationType.PERM_TASK_VOTE,
                        "Configuration Change Approved",
                        $"Configuration change '{configVote.ChangeType}' has been approved.");
                }
                else if (anyDisagree)
                {
                    configVote.Status = ConfigChangeStatus.REJECTED;
                    _db.Updateable(configVote).ExecuteCommand();

                    _notificationService.CreateRoomNotifications(room.Id,
                        NotificationType.PERM_TASK_VOTE,
                        "Configuration Change Rejected",
                        $"Configuration change '{configVote.ChangeType}' has been rejected.");
                }
            }

            return ApiResponse.Ok("Vote recorded.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to vote: {ex.Message}");
        }
    }

    /// <summary>
    /// Process expired (timed out) config change votes for a room.
    /// </summary>
    public async Task ProcessTimeouts(int roomId)
    {
        try
        {
            var room = _db.Queryable<Room>().InSingle(roomId);
            if (room == null || room.Status != RoomStatus.ACTIVE)
                return;

            var now = DateTime.Now;
            var currentTimeOfDay = now.TimeOfDay;

            var pendingVotes = _db.Queryable<ConfigChangeVote>()
                .Where(v => v.RoomId == roomId && v.Status == ConfigChangeStatus.PENDING)
                .ToList();

            foreach (var vote in pendingVotes)
            {
                var voteLocalDate = DateTime.SpecifyKind(vote.CreatedAt, DateTimeKind.Utc).ToLocalTime().Date;

                // If created today and current time has not passed deadline, skip
                if (voteLocalDate == now.Date && currentTimeOfDay <= room.DeadlineTime)
                    continue;

                // Timeout: set unvoted records to TIMEOUT
                var unvotedRecords = _db.Queryable<ConfigVoteRecord>()
                    .Where(v => v.VoteId == vote.Id && !v.Vote.HasValue)
                    .ToList();

                if (unvotedRecords.Count > 0)
                {
                    foreach (var uv in unvotedRecords)
                    {
                        uv.Vote = VoteType.TIMEOUT;
                        uv.VotedAt = DateTime.UtcNow;
                        _db.Updateable(uv).ExecuteCommand();
                    }
                }

                // Reject the proposal
                vote.Status = ConfigChangeStatus.REJECTED;
                _db.Updateable(vote).ExecuteCommand();
            }
        }
        catch
        {
            // Swallow exceptions in background processing
        }

        await Task.CompletedTask;
    }

    /// <summary>
    /// Get all pending config change proposals for a room.
    /// </summary>
    public ApiResponse<List<ConfigChangeResponse>> GetPendingChanges(int roomId)
    {
        try
        {
            var pendingVotes = _db.Queryable<ConfigChangeVote>()
                .Where(v => v.RoomId == roomId && v.Status == ConfigChangeStatus.PENDING)
                .OrderBy(v => v.CreatedAt, OrderByType.Desc)
                .ToList();

            var memberIds = new HashSet<int>();
            foreach (var v in pendingVotes)
            {
                memberIds.Add(v.ProposerId);
            }

            var members = _db.Queryable<RoomMember>().In(memberIds.ToList()).ToList();
            var memberDict = members.ToDictionary(m => m.Id);

            var result = new List<ConfigChangeResponse>();

            foreach (var vote in pendingVotes)
            {
                var voteRecords = _db.Queryable<ConfigVoteRecord>()
                    .Where(v => v.VoteId == vote.Id)
                    .ToList();

                var voterIds = voteRecords.Select(v => v.VoterId).Distinct().ToList();
                var voterMembers = _db.Queryable<RoomMember>().In(voterIds).ToList();
                var voterDict = voterMembers.ToDictionary(m => m.Id);

                object? changeDetailObj = null;
                try
                {
                    changeDetailObj = !string.IsNullOrEmpty(vote.ChangeDetail)
                        ? JsonSerializer.Deserialize<object>(vote.ChangeDetail)
                        : null;
                }
                catch { }

                var voteInfos = voteRecords.Select(v => new VoteInfo
                {
                    VoterName = voterDict.ContainsKey(v.VoterId) ? voterDict[v.VoterId].DisplayName : "Unknown",
                    Vote = v.Vote?.ToString() ?? "PENDING",
                    VotedAt = v.VotedAt ?? DateTime.MinValue
                }).ToList();

                result.Add(new ConfigChangeResponse
                {
                    Id = vote.Id,
                    ChangeType = vote.ChangeType.ToString(),
                    ChangeDetail = changeDetailObj,
                    Status = vote.Status.ToString(),
                    ProposerName = memberDict.ContainsKey(vote.ProposerId) ? memberDict[vote.ProposerId].DisplayName : "Unknown",
                    CreatedAt = vote.CreatedAt,
                    Votes = voteInfos
                });
            }

            return ApiResponse<List<ConfigChangeResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<ConfigChangeResponse>>.Fail($"Failed to get pending changes: {ex.Message}");
        }
    }

    // ==================== Private Helpers ====================

    private string? ValidateChangeDetail(ChangeType changeType, string changeDetailJson)
    {
        try
        {
            switch (changeType)
            {
                case ChangeType.ADD_TEMPLATE:
                case ChangeType.REMOVE_TEMPLATE:
                case ChangeType.UPDATE_TEMPLATE:
                    // Should contain template name(s)
                    break;

                case ChangeType.UPDATE_DEADLINE:
                    // Should contain time string like "18:00"
                    break;

                case ChangeType.UPDATE_PASSWORD:
                    // Should contain new password
                    break;

                case ChangeType.UPDATE_ALIAS:
                    // Should contain new alias
                    break;

                case ChangeType.DISMISS_ROOM:
                    // No special validation needed
                    break;
            }
        }
        catch
        {
            return "Invalid change detail format.";
        }

        return null;
    }

    /// <summary>
    /// Apply the approved configuration change to the room.
    /// </summary>
    private void ApplyChange(ConfigChangeVote configVote, Room room)
    {
        configVote.Status = ConfigChangeStatus.APPROVED;
        _db.Updateable(configVote).ExecuteCommand();

        var detail = configVote.ChangeDetail;
        var jsonDoc = JsonDocument.Parse(detail);
        var root = jsonDoc.RootElement;

        switch (configVote.ChangeType)
        {
            case ChangeType.ADD_TEMPLATE:
                ApplyAddTemplate(room, root);
                break;

            case ChangeType.REMOVE_TEMPLATE:
                ApplyRemoveTemplate(room, root);
                break;

            case ChangeType.UPDATE_TEMPLATE:
                ApplyUpdateTemplate(room, root);
                break;

            case ChangeType.UPDATE_DEADLINE:
                ApplyUpdateDeadline(room, root);
                break;

            case ChangeType.UPDATE_PASSWORD:
                ApplyUpdatePassword(room, root);
                break;

            case ChangeType.UPDATE_ALIAS:
                ApplyUpdateAlias(room, root);
                break;

            case ChangeType.DISMISS_ROOM:
                ApplyDismissRoom(room);
                break;
        }

        room.UpdatedAt = DateTime.UtcNow;
        _db.Updateable(room)
            .WhereColumns(it => it.Version)
            .ExecuteCommand();
    }

    private void ApplyAddTemplate(Room room, JsonElement detail)
    {
        string name = detail.TryGetProperty("name", out var nameProp)
            ? nameProp.GetString()!
            : detail.ValueKind == JsonValueKind.String ? detail.GetString()! : "New Template";

        var template = new CleanItemTemplate
        {
            RoomId = room.Id,
            Name = name,
            Type = "PERMANENT",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Insertable(template).ExecuteCommand();
    }

    private void ApplyRemoveTemplate(Room room, JsonElement detail)
    {
        int templateId = detail.TryGetProperty("templateId", out var idProp)
            ? idProp.GetInt32()
            : 0;

        if (templateId > 0)
        {
            var template = _db.Queryable<CleanItemTemplate>().InSingle(templateId);
            if (template != null && template.RoomId == room.Id)
            {
                template.IsActive = false;
                _db.Updateable(template).ExecuteCommand();
            }
        }
    }

    private void ApplyUpdateTemplate(Room room, JsonElement detail)
    {
        int templateId = detail.TryGetProperty("templateId", out var idProp) ? idProp.GetInt32() : 0;
        string newName = detail.TryGetProperty("name", out var nameProp) ? nameProp.GetString()! : "";

        if (templateId > 0 && !string.IsNullOrEmpty(newName))
        {
            var template = _db.Queryable<CleanItemTemplate>().InSingle(templateId);
            if (template != null && template.RoomId == room.Id)
            {
                template.Name = newName;
                _db.Updateable(template).ExecuteCommand();
            }
        }
    }

    private void ApplyUpdateDeadline(Room room, JsonElement detail)
    {
        string timeStr = detail.TryGetProperty("deadlineTime", out var tProp)
            ? tProp.GetString()!
            : detail.ValueKind == JsonValueKind.String ? detail.GetString()! : "";

        if (TimeSpan.TryParse(timeStr, out var deadline))
        {
            room.DeadlineTime = deadline;
        }
    }

    private void ApplyUpdatePassword(Room room, JsonElement detail)
    {
        string password = detail.TryGetProperty("password", out var pProp)
            ? pProp.GetString()!
            : detail.ValueKind == JsonValueKind.String ? detail.GetString()! : "";

        if (!string.IsNullOrEmpty(password))
        {
            room.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        }
    }

    private void ApplyUpdateAlias(Room room, JsonElement detail)
    {
        string alias = detail.TryGetProperty("alias", out var aProp)
            ? aProp.GetString()!
            : detail.ValueKind == JsonValueKind.String ? detail.GetString()! : "";

        room.RoomAlias = alias;
    }

    private void ApplyDismissRoom(Room room)
    {
        room.Status = RoomStatus.DISMISSED;
    }
}
