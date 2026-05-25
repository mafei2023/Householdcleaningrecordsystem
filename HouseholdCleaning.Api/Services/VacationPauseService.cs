using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class VacationPauseService
{
    private readonly ISqlSugarClient _db;
    private readonly NotificationService _notificationService;

    public VacationPauseService(ISqlSugarClient db, NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    /// <summary>
    /// Create a vacation pause request. Generates votes for all active room members.
    /// </summary>
    public ApiResponse CreatePause(CreatePauseRequest request, int requesterId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.Status != RoomStatus.ACTIVE)
                return ApiResponse.Fail("Room is not active.");

            if (!DateTime.TryParse(request.StartDate, out var startDate))
                return ApiResponse.Fail("Invalid start date format.");

            if (!DateTime.TryParse(request.EndDate, out var endDate))
                return ApiResponse.Fail("Invalid end date format.");

            if (endDate < startDate)
                return ApiResponse.Fail("End date must be after start date.");

            // Check for overlapping active pauses
            var utcStart = DateTime.SpecifyKind(startDate, DateTimeKind.Local).ToUniversalTime();
            var utcEnd = DateTime.SpecifyKind(endDate, DateTimeKind.Local).ToUniversalTime();

            var overlapping = _db.Queryable<VacationPause>()
                .Where(p => p.RoomId == room.Id
                    && p.Status == PauseStatus.ACTIVE
                    && p.StartDate <= utcEnd
                    && p.EndDate >= utcStart)
                .Any();

            if (overlapping)
                return ApiResponse.Fail("There is already an active pause covering this date range.");

            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == room.Id && m.IsActive)
                .ToList();

            _db.Ado.BeginTran();

            try
            {
                var pause = new VacationPause
                {
                    RoomId = room.Id,
                    StartDate = utcStart,
                    EndDate = utcEnd,
                    Status = PauseStatus.PENDING,
                    CreatedAt = DateTime.UtcNow
                };

                long pauseId = _db.Insertable(pause).ExecuteReturnSnowflakeId();
                pause.Id = (int)pauseId;

                // Generate votes for all active room members
                var votes = activeMembers.Select(m => new PauseVote
                {
                    PauseId = pause.Id,
                    VoterId = m.Id
                }).ToList();

                _db.Insertable(votes).ExecuteCommand();

                _db.Ado.CommitTran();

                // Send notifications to all members
                var requesterName = activeMembers.FirstOrDefault(m => m.Id == requesterId)?.DisplayName ?? "A member";
                _notificationService.CreateRoomNotifications(room.Id,
                    NotificationType.PAUSE_VOTE,
                    "New Vacation Pause Request",
                    $"{requesterName} has proposed a vacation pause from {request.StartDate} to {request.EndDate}. Please vote.",
                    excludeMemberId: requesterId);

                return ApiResponse.Ok("Pause created successfully. Votes have been generated.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to create pause: {ex.Message}");
        }
    }

    /// <summary>
    /// Vote on a vacation pause request.
    /// </summary>
    public ApiResponse Vote(int pauseId, PauseVoteRequest request, int voterId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            var pause = _db.Queryable<VacationPause>().InSingle(pauseId);
            if (pause == null || pause.RoomId != room.Id)
                return ApiResponse.Fail("Pause request not found.");

            if (pause.Status != PauseStatus.PENDING)
                return ApiResponse.Fail("This pause request is no longer pending.");

            var vote = _db.Queryable<PauseVote>()
                .First(v => v.PauseId == pauseId && v.VoterId == voterId);

            if (vote == null)
                return ApiResponse.Fail("You are not authorized to vote on this pause.");

            if (vote.Vote.HasValue && vote.VotedAt.HasValue)
                return ApiResponse.Fail("You have already voted on this pause.");

            var voteType = Enum.Parse<VoteType>(request.Vote);

            vote.Vote = voteType;
            vote.VotedAt = DateTime.UtcNow;

            _db.Updateable(vote).ExecuteCommand();

            // Check if all votes are in
            var allVotes = _db.Queryable<PauseVote>()
                .Where(v => v.PauseId == pauseId)
                .ToList();

            bool allVoted = allVotes.All(v => v.Vote.HasValue);

            if (allVoted)
            {
                var allAgree = allVotes.All(v => v.Vote == VoteType.AGREE);
                var anyDisagree = allVotes.Any(v => v.Vote == VoteType.DISAGREE || v.Vote == VoteType.TIMEOUT);

                if (allAgree)
                {
                    pause.Status = PauseStatus.ACTIVE;
                    _db.Updateable(pause).ExecuteCommand();

                    _notificationService.CreateRoomNotifications(room.Id,
                        NotificationType.PAUSE_VOTE,
                        "Vacation Pause Approved",
                        $"Vacation pause from {DateTime.SpecifyKind(pause.StartDate, DateTimeKind.Utc).ToLocalTime():yyyy-MM-dd} to {DateTime.SpecifyKind(pause.EndDate, DateTimeKind.Utc).ToLocalTime():yyyy-MM-dd} has been approved.");
                }
                else if (anyDisagree)
                {
                    pause.Status = PauseStatus.REJECTED;
                    _db.Updateable(pause).ExecuteCommand();

                    _notificationService.CreateRoomNotifications(room.Id,
                        NotificationType.PAUSE_VOTE,
                        "Vacation Pause Rejected",
                        $"Vacation pause request has been rejected.");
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
    /// Get all active pauses for a room.
    /// </summary>
    public ApiResponse<List<VacationPauseResponse>> GetActivePauses(int roomId)
    {
        try
        {
            var pauses = _db.Queryable<VacationPause>()
                .Where(p => p.RoomId == roomId && p.Status == PauseStatus.ACTIVE)
                .OrderBy(p => p.StartDate)
                .ToList();

            var result = new List<VacationPauseResponse>();

            foreach (var pause in pauses)
            {
                var votes = _db.Queryable<PauseVote>()
                    .Where(v => v.PauseId == pause.Id)
                    .ToList();

                var voterIds = votes.Select(v => v.VoterId).Distinct().ToList();
                var voterMembers = _db.Queryable<RoomMember>().In(voterIds).ToList();
                var voterDict = voterMembers.ToDictionary(m => m.Id);

                // Find requester (first voter, or the creator)
                var requester = voterMembers.FirstOrDefault();
                var requesterName = requester?.DisplayName ?? "Unknown";

                var voteInfos = votes.Select(v => new VoteInfo
                {
                    VoterName = voterDict.ContainsKey(v.VoterId) ? voterDict[v.VoterId].DisplayName : "Unknown",
                    Vote = v.Vote?.ToString() ?? "PENDING",
                    VotedAt = v.VotedAt ?? DateTime.MinValue
                }).ToList();

                result.Add(new VacationPauseResponse
                {
                    Id = pause.Id,
                    StartDate = DateTime.SpecifyKind(pause.StartDate, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd"),
                    EndDate = DateTime.SpecifyKind(pause.EndDate, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd"),
                    Status = pause.Status.ToString(),
                    CreatedAt = pause.CreatedAt,
                    RequesterName = requesterName,
                    Votes = voteInfos
                });
            }

            return ApiResponse<List<VacationPauseResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<VacationPauseResponse>>.Fail($"Failed to get active pauses: {ex.Message}");
        }
    }

    /// <summary>
    /// Check if a given date falls within any ACTIVE pause for the room.
    /// </summary>
    public bool IsDatePaused(int roomId, DateTime date)
    {
        try
        {
            var targetDate = date.Date;
            var utcTargetStart = DateTime.SpecifyKind(targetDate, DateTimeKind.Local).ToUniversalTime();
            var utcTargetEnd = DateTime.SpecifyKind(targetDate.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            return _db.Queryable<VacationPause>()
                .Where(p => p.RoomId == roomId
                    && p.Status == PauseStatus.ACTIVE
                    && p.StartDate < utcTargetEnd
                    && p.EndDate >= utcTargetStart)
                .Any();
        }
        catch
        {
            return false;
        }
    }
}
