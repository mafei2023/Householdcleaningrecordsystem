using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class ScheduleRequestService
{
    private readonly ISqlSugarClient _db;
    private readonly NotificationService _notificationService;

    public ScheduleRequestService(ISqlSugarClient db, NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    /// <summary>
    /// Create a schedule change request (LEAVE, DEFER, SWAP, ADVANCE).
    /// </summary>
    public ApiResponse CreateRequest(CreateScheduleRequest request, int requesterId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.Status != RoomStatus.ACTIVE)
                return ApiResponse.Fail("Room is not active.");

            var requestType = Enum.Parse<RequestType>(request.RequestType);

            // Validate based on request type
            var validationError = ValidateRequest(room, request, requestType, requesterId);
            if (validationError != null)
                return ApiResponse.Fail(validationError);

            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == room.Id && m.IsActive)
                .ToList();

            var now = DateTime.UtcNow;

            _db.Ado.BeginTran();

            try
            {
                // Handle ADVANCE with violations: self-approve immediately
                if (requestType == RequestType.ADVANCE)
                {
                    var requesterStats = _db.Queryable<MemberStatistic>()
                        .First(s => s.RoomId == room.Id && s.MemberId == requesterId);

                    if (requesterStats != null && requesterStats.TotalViolations > 0)
                    {
                        // Self-approve: reduce violations, keep today's schedule
                        requesterStats.TotalViolations--;
                        requesterStats.UpdatedAt = DateTime.UtcNow;
                        _db.Updateable(requesterStats).ExecuteCommand();

                        _db.Ado.CommitTran();

                        return ApiResponse.Ok("ADVANCE self-approved. Violation count reduced by 1.");
                    }
                }

                // Determine target member for SWAP
                int? targetMemberId = request.TargetMemberId;

                // Create the schedule request
                var scheduleRequest = new ScheduleRequest
                {
                    RoomId = room.Id,
                    RequesterId = requesterId,
                    RequestType = requestType,
                    OriginalScheduleId = request.OriginalScheduleId,
                    TargetDate = request.TargetDate != null
                        ? DateTime.SpecifyKind(DateTime.Parse(request.TargetDate), DateTimeKind.Local).ToUniversalTime()
                        : null,
                    TargetMemberId = targetMemberId,
                    Reason = request.Reason,
                    Status = RequestStatus.PENDING,
                    CreatedAt = now
                };

                long requestId = _db.Insertable(scheduleRequest).ExecuteReturnSnowflakeId();
                scheduleRequest.Id = (int)requestId;

                // Generate votes based on request type
                List<RequestVote> votes;

                if (requestType == RequestType.SWAP && targetMemberId.HasValue)
                {
                    // SWAP: single vote for target member
                    votes = new List<RequestVote>
                    {
                        new RequestVote
                        {
                            RequestId = scheduleRequest.Id,
                            VoterId = targetMemberId.Value
                        }
                    };
                }
                else
                {
                    // LEAVE, DEFER, ADVANCE: votes for all other active members
                    votes = activeMembers
                        .Where(m => m.Id != requesterId)
                        .Select(m => new RequestVote
                        {
                            RequestId = scheduleRequest.Id,
                            VoterId = m.Id
                        })
                        .ToList();
                }

                if (votes.Count > 0)
                {
                    _db.Insertable(votes).ExecuteCommand();
                }
                else
                {
                    // No votes needed (e.g., SWAP with only 1 member)
                    // Auto-approve
                    ApproveRequest(scheduleRequest, room, now);
                }

                _db.Ado.CommitTran();

                // Send notifications to voters
                var requesterName = activeMembers.FirstOrDefault(m => m.Id == requesterId)?.DisplayName ?? "A member";
                var voterIds = votes.Select(v => v.VoterId).ToList();

                foreach (var voterId in voterIds)
                {
                    _notificationService.CreateNotification(room.Id, voterId,
                        NotificationType.SCHEDULE_REQ_VOTE,
                        "New Schedule Change Request",
                        $"{requesterName} has requested a {requestType} for {request.TargetDate ?? "today"}. Please vote.");
                }

                return ApiResponse.Ok("Request created successfully.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to create request: {ex.Message}");
        }
    }

    /// <summary>
    /// Vote on a schedule change request.
    /// </summary>
    public ApiResponse Vote(int requestId, VoteRequest request, int voterId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            var scheduleRequest = _db.Queryable<ScheduleRequest>().InSingle(requestId);
            if (scheduleRequest == null || scheduleRequest.RoomId != room.Id)
                return ApiResponse.Fail("Request not found.");

            if (scheduleRequest.Status != RequestStatus.PENDING)
                return ApiResponse.Fail("Request is no longer pending.");

            var vote = _db.Queryable<RequestVote>()
                .First(v => v.RequestId == requestId && v.VoterId == voterId);

            if (vote == null)
                return ApiResponse.Fail("You are not authorized to vote on this request.");

            if (vote.Vote.HasValue && vote.VotedAt.HasValue)
                return ApiResponse.Fail("You have already voted on this request.");

            var voteType = Enum.Parse<VoteType>(request.Vote);

            vote.Vote = voteType;
            vote.VotedAt = DateTime.UtcNow;

            _db.Updateable(vote).ExecuteCommand();

            // Check if all votes are in
            var allVotes = _db.Queryable<RequestVote>()
                .Where(v => v.RequestId == requestId)
                .ToList();

            bool allVoted = allVotes.All(v => v.Vote.HasValue);

            if (allVoted)
            {
                var allAgree = allVotes.All(v => v.Vote == VoteType.AGREE);
                var anyDisagree = allVotes.Any(v => v.Vote == VoteType.DISAGREE || v.Vote == VoteType.TIMEOUT);

                var now = DateTime.UtcNow;

                if (allAgree)
                {
                    ApproveRequest(scheduleRequest, room, now);
                }
                else if (anyDisagree)
                {
                    RejectRequest(scheduleRequest, now);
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
    /// Process expired (timed out) requests for a room.
    /// Auto-reject requests where deadline has passed.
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

            var pendingRequests = _db.Queryable<ScheduleRequest>()
                .Where(r => r.RoomId == roomId && r.Status == RequestStatus.PENDING)
                .ToList();

            foreach (var req in pendingRequests)
            {
                var requestLocalDate = DateTime.SpecifyKind(req.CreatedAt, DateTimeKind.Utc).ToLocalTime().Date;

                // If request was created today and current time has not passed deadline, skip
                if (requestLocalDate == now.Date && currentTimeOfDay <= room.DeadlineTime)
                    continue;

                // Timeout: set unvoted votes to TIMEOUT (counts as DISAGREE)
                var unvotedVotes = _db.Queryable<RequestVote>()
                    .Where(v => v.RequestId == req.Id && !v.Vote.HasValue)
                    .ToList();

                if (unvotedVotes.Count > 0)
                {
                    foreach (var uv in unvotedVotes)
                    {
                        uv.Vote = VoteType.TIMEOUT;
                        uv.VotedAt = DateTime.UtcNow;
                        _db.Updateable(uv).ExecuteCommand();
                    }
                }

                // Reject the request
                RejectRequest(req, DateTime.UtcNow);
            }
        }
        catch
        {
            // Swallow exceptions in background processing
        }

        await Task.CompletedTask;
    }

    /// <summary>
    /// Get all pending requests for a room that are relevant to the given member.
    /// </summary>
    public ApiResponse<List<ScheduleRequestResponse>> GetPendingRequests(int roomId, int memberId)
    {
        try
        {
            var requests = _db.Queryable<ScheduleRequest>()
                .Where(r => r.RoomId == roomId && r.Status == RequestStatus.PENDING)
                .ToList();

            var memberIds = new HashSet<int>();
            foreach (var r in requests)
            {
                memberIds.Add(r.RequesterId);
                if (r.TargetMemberId.HasValue) memberIds.Add(r.TargetMemberId.Value);
            }

            var members = _db.Queryable<RoomMember>().In(memberIds.ToList()).ToList();
            var memberDict = members.ToDictionary(m => m.Id);

            var result = new List<ScheduleRequestResponse>();

            foreach (var req in requests)
            {
                var votes = _db.Queryable<RequestVote>()
                    .Where(v => v.RequestId == req.Id)
                    .ToList();

                var voteVoterIds = votes.Select(v => v.VoterId).Distinct().ToList();
                var voterMembers = _db.Queryable<RoomMember>().In(voteVoterIds).ToList();
                var voterDict = voterMembers.ToDictionary(m => m.Id);

                var voteInfos = votes.Select(v => new VoteInfo
                {
                    VoterName = voterDict.ContainsKey(v.VoterId) ? voterDict[v.VoterId].DisplayName : "Unknown",
                    Vote = v.Vote?.ToString() ?? "PENDING",
                    VotedAt = v.VotedAt ?? DateTime.MinValue
                }).ToList();

                result.Add(new ScheduleRequestResponse
                {
                    Id = req.Id,
                    RequestType = req.RequestType.ToString(),
                    RequesterName = memberDict.ContainsKey(req.RequesterId) ? memberDict[req.RequesterId].DisplayName : "Unknown",
                    OriginalScheduleDate = req.OriginalScheduleId.HasValue
                        ? DateTime.SpecifyKind(
                            _db.Queryable<CleaningSchedule>().InSingle(req.OriginalScheduleId.Value)?.ScheduleDate ?? DateTime.MinValue,
                            DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd")
                        : null,
                    TargetDate = req.TargetDate.HasValue
                        ? DateTime.SpecifyKind(req.TargetDate.Value, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd")
                        : null,
                    TargetMemberName = req.TargetMemberId.HasValue && memberDict.ContainsKey(req.TargetMemberId.Value)
                        ? memberDict[req.TargetMemberId.Value].DisplayName
                        : null,
                    Reason = req.Reason,
                    Status = req.Status.ToString(),
                    CreatedAt = req.CreatedAt,
                    Votes = voteInfos
                });
            }

            return ApiResponse<List<ScheduleRequestResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<ScheduleRequestResponse>>.Fail($"Failed to get pending requests: {ex.Message}");
        }
    }

    // ==================== Private Helpers ====================

    private string? ValidateRequest(Room room, CreateScheduleRequest request, RequestType requestType, int requesterId)
    {
        var localToday = DateTime.Today;
        var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
        var utcTodayEnd = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

        var todaySchedule = _db.Queryable<CleaningSchedule>()
            .Where(s => s.RoomId == room.Id
                && s.ScheduleDate >= utcTodayStart
                && s.ScheduleDate < utcTodayEnd)
            .First();

        switch (requestType)
        {
            case RequestType.LEAVE:
                if (todaySchedule == null)
                    return "No schedule found for today.";
                if (todaySchedule.AssignedMemberId != requesterId)
                    return "Only today's assigned member can request LEAVE.";
                break;

            case RequestType.DEFER:
                if (todaySchedule == null)
                    return "No schedule found for today.";
                if (todaySchedule.AssignedMemberId != requesterId)
                    return "Only today's assigned member can request DEFER.";
                if (request.TargetDate == null)
                    return "Target date is required for DEFER request.";
                var targetLocalDate = DateTime.Parse(request.TargetDate);
                var maxDeferDate = localToday.AddDays(room.MaxDeferDays);
                if (targetLocalDate > maxDeferDate)
                    return $"Target date exceeds maximum defer days ({room.MaxDeferDays}).";
                // Check if target date already has a schedule
                var targetUtcDate = DateTime.SpecifyKind(targetLocalDate, DateTimeKind.Local).ToUniversalTime();
                var existingSchedule = _db.Queryable<CleaningSchedule>()
                    .Where(s => s.RoomId == room.Id
                        && s.ScheduleDate.Date == targetUtcDate.Date
                        && s.Status != ScheduleStatus.CANCELLED)
                    .Any();
                if (existingSchedule)
                    return "Target date already has a schedule.";
                break;

            case RequestType.SWAP:
                if (todaySchedule == null)
                    return "No schedule found for today.";
                if (todaySchedule.AssignedMemberId != requesterId)
                    return "Only today's assigned member can request SWAP.";
                if (request.TargetMemberId == null)
                    return "Target member is required for SWAP request.";
                if (request.TargetMemberId == requesterId)
                    return "Cannot swap with yourself.";
                break;

            case RequestType.ADVANCE:
                // Verify requester is the NEXT scheduled person
                var nextSchedule = _db.Queryable<CleaningSchedule>()
                    .Where(s => s.RoomId == room.Id
                        && s.ScheduleDate > utcTodayEnd
                        && s.Status != ScheduleStatus.CANCELLED)
                    .OrderBy(s => s.ScheduleDate)
                    .First();

                if (nextSchedule == null || nextSchedule.AssignedMemberId != requesterId)
                    return "Only the next scheduled person can request ADVANCE.";
                break;
        }

        return null; // No validation error
    }

    private void ApproveRequest(ScheduleRequest scheduleRequest, Room room, DateTime now)
    {
        scheduleRequest.Status = RequestStatus.APPROVED;
        scheduleRequest.DecidedAt = now;
        _db.Updateable(scheduleRequest).ExecuteCommand();

        switch (scheduleRequest.RequestType)
        {
            case RequestType.LEAVE:
                ApproveLeave(scheduleRequest, room);
                break;

            case RequestType.DEFER:
                ApproveDefer(scheduleRequest, room);
                break;

            case RequestType.SWAP:
                ApproveSwap(scheduleRequest);
                break;

            case RequestType.ADVANCE:
                ApproveAdvance(scheduleRequest, room);
                break;
        }
    }

    private void ApproveLeave(ScheduleRequest scheduleRequest, Room room)
    {
        if (!scheduleRequest.OriginalScheduleId.HasValue) return;

        var schedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleRequest.OriginalScheduleId.Value);
        if (schedule != null)
        {
            schedule.Status = ScheduleStatus.CANCELLED;
            _db.Updateable(schedule).ExecuteCommand();
        }

        // Increment total_leave_count for requester
        var stats = _db.Queryable<MemberStatistic>()
            .First(s => s.RoomId == room.Id && s.MemberId == scheduleRequest.RequesterId);
        if (stats != null)
        {
            stats.TotalLeaveCount++;
            stats.UpdatedAt = DateTime.UtcNow;
            _db.Updateable(stats).ExecuteCommand();
        }
    }

    private void ApproveDefer(ScheduleRequest scheduleRequest, Room room)
    {
        // Cancel original schedule
        if (scheduleRequest.OriginalScheduleId.HasValue)
        {
            var originalSchedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleRequest.OriginalScheduleId.Value);
            if (originalSchedule != null)
            {
                originalSchedule.Status = ScheduleStatus.CANCELLED;
                _db.Updateable(originalSchedule).ExecuteCommand();
            }
        }

        // Create new schedule on target date
        if (scheduleRequest.TargetDate.HasValue)
        {
            var templates = _db.Queryable<CleanItemTemplate>()
                .Where(t => t.RoomId == room.Id && t.IsActive)
                .ToList();

            var newSchedule = new CleaningSchedule
            {
                RoomId = room.Id,
                ScheduleDate = scheduleRequest.TargetDate.Value,
                Period = PeriodType.ALL_DAY,
                AssignedMemberId = scheduleRequest.RequesterId,
                Status = ScheduleStatus.PENDING,
                IsBacklog = false,
                CreatedAt = DateTime.UtcNow
            };

            long newScheduleId = _db.Insertable(newSchedule).ExecuteReturnSnowflakeId();
            newSchedule.Id = (int)newScheduleId;

            var items = templates.Select(t => new CleaningScheduleItem
            {
                ScheduleId = newSchedule.Id,
                ItemName = t.Name,
                Source = ItemSource.PERMANENT,
                Status = ItemStatus.PENDING,
                Version = 0
            }).ToList();

            _db.Insertable(items).ExecuteCommand();
        }
    }

    private void ApproveSwap(ScheduleRequest scheduleRequest)
    {
        if (!scheduleRequest.OriginalScheduleId.HasValue || !scheduleRequest.TargetMemberId.HasValue)
            return;

        var schedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleRequest.OriginalScheduleId.Value);
        if (schedule != null)
        {
            // Swap: the requester's schedule gets assigned to target member
            schedule.AssignedMemberId = scheduleRequest.TargetMemberId.Value;
            _db.Updateable(schedule).ExecuteCommand();
        }
    }

    private void ApproveAdvance(ScheduleRequest scheduleRequest, Room room)
    {
        // Cancel current schedule (if exists)
        if (scheduleRequest.OriginalScheduleId.HasValue)
        {
            var currentSchedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleRequest.OriginalScheduleId.Value);
            if (currentSchedule != null)
            {
                currentSchedule.Status = ScheduleStatus.CANCELLED;
                _db.Updateable(currentSchedule).ExecuteCommand();
            }
        }

        // Create new schedule on target date
        if (scheduleRequest.TargetDate.HasValue)
        {
            var templates = _db.Queryable<CleanItemTemplate>()
                .Where(t => t.RoomId == room.Id && t.IsActive)
                .ToList();

            var newSchedule = new CleaningSchedule
            {
                RoomId = room.Id,
                ScheduleDate = scheduleRequest.TargetDate.Value,
                Period = PeriodType.ALL_DAY,
                AssignedMemberId = scheduleRequest.RequesterId,
                Status = ScheduleStatus.PENDING,
                IsBacklog = false,
                CreatedAt = DateTime.UtcNow
            };

            long newScheduleId = _db.Insertable(newSchedule).ExecuteReturnSnowflakeId();
            newSchedule.Id = (int)newScheduleId;

            var items = templates.Select(t => new CleaningScheduleItem
            {
                ScheduleId = newSchedule.Id,
                ItemName = t.Name,
                Source = ItemSource.PERMANENT,
                Status = ItemStatus.PENDING,
                Version = 0
            }).ToList();

            _db.Insertable(items).ExecuteCommand();
        }
    }

    private void RejectRequest(ScheduleRequest scheduleRequest, DateTime now)
    {
        scheduleRequest.Status = RequestStatus.REJECTED;
        scheduleRequest.DecidedAt = now;
        _db.Updateable(scheduleRequest).ExecuteCommand();
    }
}
