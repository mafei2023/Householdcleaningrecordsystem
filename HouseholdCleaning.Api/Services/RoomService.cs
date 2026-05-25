using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class RoomService
{
    private readonly ISqlSugarClient _db;

    public RoomService(ISqlSugarClient db)
    {
        _db = db;
    }

    /// <summary>
    /// Join or create a room by room code.
    /// </summary>
    public ApiResponse<JoinRoomResponse> JoinRoom(JoinRoomRequest request)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);

            if (room == null)
            {
                return CreateNewRoom(request);
            }

            if (room.Status == RoomStatus.ACTIVE)
            {
                return JoinActiveRoom(room, request);
            }

            if (room.Status == RoomStatus.BUILDING)
            {
                return JoinBuildingRoom(room, request);
            }

            return ApiResponse<JoinRoomResponse>.Fail("Room is dismissed.");
        }
        catch (Exception ex)
        {
            return ApiResponse<JoinRoomResponse>.Fail($"Failed to join room: {ex.Message}");
        }
    }

    private ApiResponse<JoinRoomResponse> CreateNewRoom(JoinRoomRequest request)
    {
        var token = Guid.NewGuid().ToString("N");
        var room = new Room
        {
            RoomCode = request.RoomCode,
            CreatorToken = token,
            Status = RoomStatus.BUILDING,
            CleanIntervalDays = 1,
            TimeGranularity = TimeGranularity.DAY,
            MaxDeferDays = 30,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = 0
        };

        var roomId = _db.Insertable(room).ExecuteReturnIdentity();
        room.Id = roomId;

        var member = new RoomMember
        {
            RoomId = roomId,
            UserToken = token,
            DisplayName = request.DisplayName ?? "Creator",
            Role = MemberRole.CREATOR,
            JoinOrder = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var memberId = _db.Insertable(member).ExecuteReturnIdentity();
        member.Id = memberId;

        // Initialize member statistics
        var stats = new MemberStatistic
        {
            RoomId = roomId,
            MemberId = memberId,
            TotalCompleted = 0,
            TotalViolations = 0,
            TotalAuditCount = 0,
            TotalRejectedCount = 0,
            TotalLeaveCount = 0,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Insertable(stats).ExecuteCommand();

        return ApiResponse<JoinRoomResponse>.Ok(MapToJoinResponse(room, member, token));
    }

    private ApiResponse<JoinRoomResponse> JoinActiveRoom(Room room, JoinRoomRequest request)
    {
        // Check password if room has one
        if (!string.IsNullOrEmpty(room.PasswordHash))
        {
            if (string.IsNullOrEmpty(request.Password) || !BCrypt.Net.BCrypt.Verify(request.Password, room.PasswordHash))
            {
                return ApiResponse<JoinRoomResponse>.Fail("Incorrect room password.");
            }
        }

        // If user has an existing token, try to find their membership
        if (!string.IsNullOrEmpty(request.UserToken))
        {
            var existingMember = _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.UserToken == request.UserToken && m.IsActive);

            if (existingMember != null)
            {
                return ApiResponse<JoinRoomResponse>.Ok(MapToJoinResponse(room, existingMember, request.UserToken!));
            }
        }

        // Not a recognized member — return all active members for identity selection
        var members = _db.Queryable<RoomMember>()
            .Where(m => m.RoomId == room.Id && m.IsActive)
            .OrderBy(m => m.JoinOrder)
            .ToList();

        var memberInfos = members.Select(m => new MemberInfo
        {
            MemberId = m.Id,
            DisplayName = m.DisplayName,
            JoinOrder = m.JoinOrder,
            HasPassword = !string.IsNullOrEmpty(m.PasswordHash)
        }).ToList();

        return ApiResponse<JoinRoomResponse>.Ok(new JoinRoomResponse
        {
            RoomId = room.Id,
            RoomCode = room.RoomCode,
            RoomAlias = room.RoomAlias ?? "",
            Status = room.Status.ToString(),
            UserToken = "",
            MemberId = 0,
            DisplayName = "",
            Role = "",
            IsCreator = false,
            Members = memberInfos
        });
    }

    private ApiResponse<JoinRoomResponse> JoinBuildingRoom(Room room, JoinRoomRequest request)
    {
        // In building mode, any token (even empty) is accepted to create a new member
        var token = Guid.NewGuid().ToString("N");

        // Auto-increment join_order
        var maxOrder = _db.Queryable<RoomMember>()
            .Where(m => m.RoomId == room.Id)
            .Max(m => m.JoinOrder);

        var member = new RoomMember
        {
            RoomId = room.Id,
            UserToken = token,
            DisplayName = request.DisplayName ?? $"Member{maxOrder + 1}",
            Role = MemberRole.MEMBER,
            JoinOrder = maxOrder + 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var memberId = _db.Insertable(member).ExecuteReturnIdentity();
        member.Id = memberId;

        // Initialize member statistics
        var stats = new MemberStatistic
        {
            RoomId = room.Id,
            MemberId = memberId,
            TotalCompleted = 0,
            TotalViolations = 0,
            TotalAuditCount = 0,
            TotalRejectedCount = 0,
            TotalLeaveCount = 0,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Insertable(stats).ExecuteCommand();

        return ApiResponse<JoinRoomResponse>.Ok(MapToJoinResponse(room, member, token));
    }

    /// <summary>
    /// User selects their identity from the member list.
    /// </summary>
    public ApiResponse<JoinRoomResponse> SelectIdentity(SelectIdentityRequest request)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse<JoinRoomResponse>.Fail("Room not found.");

            var member = _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.Id == request.MemberId && m.IsActive);

            if (member == null)
                return ApiResponse<JoinRoomResponse>.Fail("Member not found or inactive.");

            // If that member has a password, verify it
            if (!string.IsNullOrEmpty(member.PasswordHash))
            {
                if (string.IsNullOrEmpty(request.Password) || !BCrypt.Net.BCrypt.Verify(request.Password, member.PasswordHash))
                {
                    return ApiResponse<JoinRoomResponse>.Fail("Incorrect member password.");
                }
            }

            // Generate new token and update member
            var newToken = Guid.NewGuid().ToString("N");
            member.UserToken = newToken;
            _db.Updateable(member).ExecuteCommand();

            return ApiResponse<JoinRoomResponse>.Ok(MapToJoinResponse(room, member, newToken));
        }
        catch (Exception ex)
        {
            return ApiResponse<JoinRoomResponse>.Fail($"Failed to select identity: {ex.Message}");
        }
    }

    /// <summary>
    /// Creator configures room settings.
    /// </summary>
    public ApiResponse SetupRoom(SetupRoomRequest request)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            // Verify creator token
            if (room.CreatorToken != request.UserToken)
                return ApiResponse.Fail("Only the creator can configure room settings.");

            // Parse deadline time
            if (!TimeSpan.TryParse(request.DeadlineTime, out var deadline))
                return ApiResponse.Fail("Invalid deadline_time format. Use HH:mm.");

            room.CleanIntervalDays = request.CleanIntervalDays;
            room.TimeGranularity = Enum.Parse<TimeGranularity>(request.TimeGranularity);
            room.DeadlineTime = deadline;
            room.MaxDeferDays = request.MaxDeferDays;
            room.RoomAlias = request.RoomAlias;

            // Hash password if provided
            if (!string.IsNullOrEmpty(request.RoomPassword))
            {
                room.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.RoomPassword);
            }

            room.UpdatedAt = DateTime.UtcNow;

            _db.Updateable(room)
                .WhereColumns(it => it.Version)
                .ExecuteCommand();

            // Insert template names
            if (request.Templates != null && request.Templates.Count > 0)
            {
                var templateEntities = request.Templates.Select(name => new CleanItemTemplate
                {
                    RoomId = room.Id,
                    Name = name,
                    Type = "PERMANENT",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }).ToList();

                _db.Insertable(templateEntities).ExecuteCommand();
            }

            return ApiResponse.Ok("Room configured successfully.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to setup room: {ex.Message}");
        }
    }

    /// <summary>
    /// Creator finalizes room creation, activating it and generating the first schedule.
    /// </summary>
    public ApiResponse CompleteCreation(CreateCompleteRequest request)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.CreatorToken != request.UserToken)
                return ApiResponse.Fail("Only the creator can complete room creation.");

            if (room.Status != RoomStatus.BUILDING)
                return ApiResponse.Fail("Room is not in building state.");

            // Verify at least 2 active members
            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == room.Id && m.IsActive)
                .OrderBy(m => m.JoinOrder)
                .ToList();

            if (activeMembers.Count < 2)
                return ApiResponse.Fail("At least 2 active members are required to activate the room.");

            var templates = _db.Queryable<CleanItemTemplate>()
                .Where(t => t.RoomId == room.Id && t.IsActive)
                .ToList();

            if (templates.Count == 0)
                return ApiResponse.Fail("At least one cleaning template must be configured.");

            _db.Ado.BeginTran();

            try
            {
                // Set room to ACTIVE
                room.Status = RoomStatus.ACTIVE;
                room.UpdatedAt = DateTime.UtcNow;
                _db.Updateable(room)
                    .WhereColumns(it => it.Version)
                    .ExecuteCommand();

                var localToday = DateTime.Today;
                var utcToday = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();

                // Generate schedules for today + next 30 days
                for (int dayOffset = 0; dayOffset <= 30; dayOffset++)
                {
                    var scheduleLocalDate = localToday.AddDays(dayOffset);
                    var scheduleUtcDate = DateTime.SpecifyKind(scheduleLocalDate, DateTimeKind.Local).ToUniversalTime();

                    // Determine assigned member via round-robin
                    int memberIndex = dayOffset % activeMembers.Count;
                    var assignedMember = activeMembers[memberIndex];

                    var schedule = new CleaningSchedule
                    {
                        RoomId = room.Id,
                        ScheduleDate = scheduleUtcDate,
                        Period = PeriodType.ALL_DAY,
                        AssignedMemberId = assignedMember.Id,
                        Status = dayOffset == 0 ? ScheduleStatus.PENDING : ScheduleStatus.PENDING,
                        IsBacklog = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    long scheduleId = _db.Insertable(schedule).ExecuteReturnSnowflakeId();
                    schedule.Id = (int)scheduleId;

                    // Create schedule items from templates
                    var items = templates.Select(t => new CleaningScheduleItem
                    {
                        ScheduleId = schedule.Id,
                        ItemName = t.Name,
                        Source = ItemSource.PERMANENT,
                        Status = ItemStatus.PENDING,
                        Version = 0
                    }).ToList();

                    _db.Insertable(items).ExecuteCommand();
                }

                _db.Ado.CommitTran();

                return ApiResponse.Ok("Room activated successfully. Cleaning schedule generated.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to complete room creation: {ex.Message}");
        }
    }

    /// <summary>
    /// Creator kicks a member from the room (sets is_active=0).
    /// </summary>
    public ApiResponse KickMember(KickMemberRequest request)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == request.RoomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            if (room.CreatorToken != request.UserToken)
                return ApiResponse.Fail("Only the creator can kick members.");

            var member = _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.Id == request.TargetMemberId);

            if (member == null)
                return ApiResponse.Fail("Target member not found.");

            if (member.Role == MemberRole.CREATOR)
                return ApiResponse.Fail("Cannot kick the room creator.");

            member.IsActive = false;
            _db.Updateable(member).ExecuteCommand();

            return ApiResponse.Ok("Member removed successfully.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to kick member: {ex.Message}");
        }
    }

    /// <summary>
    /// Get room information with member counts.
    /// </summary>
    public ApiResponse<RoomInfoResponse> GetRoomInfo(string roomCode, string userToken)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == roomCode);
            if (room == null)
                return ApiResponse<RoomInfoResponse>.Fail("Room not found.");

            // Verify token is valid for this room
            var member = _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.UserToken == userToken && m.IsActive);

            if (member == null)
                return ApiResponse<RoomInfoResponse>.Fail("Invalid token.");

            var totalMembers = _db.Queryable<RoomMember>().Count(m => m.RoomId == room.Id);
            var activeMembers = _db.Queryable<RoomMember>().Count(m => m.RoomId == room.Id && m.IsActive);

            return ApiResponse<RoomInfoResponse>.Ok(new RoomInfoResponse
            {
                Id = room.Id,
                RoomCode = room.RoomCode,
                RoomAlias = room.RoomAlias ?? "",
                Status = room.Status.ToString(),
                CleanIntervalDays = room.CleanIntervalDays,
                TimeGranularity = room.TimeGranularity.ToString(),
                DeadlineTime = room.DeadlineTime.ToString(@"hh\:mm"),
                MaxDeferDays = room.MaxDeferDays,
                CreatedAt = room.CreatedAt,
                MemberCount = totalMembers,
                ActiveMemberCount = activeMembers
            });
        }
        catch (Exception ex)
        {
            return ApiResponse<RoomInfoResponse>.Fail($"Failed to get room info: {ex.Message}");
        }
    }

    /// <summary>
    /// Verify that a user token is valid for a given room.
    /// Returns the RoomMember if valid, or null.
    /// </summary>
    public RoomMember? VerifyToken(string roomCode, string userToken)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == roomCode);
            if (room == null)
                return null;

            return _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.UserToken == userToken && m.IsActive);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Member voluntarily leaves the room (sets is_active=0).
    /// </summary>
    public ApiResponse LeaveRoom(string roomCode, int memberId)
    {
        try
        {
            var room = _db.Queryable<Room>().First(r => r.RoomCode == roomCode);
            if (room == null)
                return ApiResponse.Fail("Room not found.");

            var member = _db.Queryable<RoomMember>()
                .First(m => m.RoomId == room.Id && m.Id == memberId);

            if (member == null)
                return ApiResponse.Fail("Member not found.");

            if (member.Role == MemberRole.CREATOR)
                return ApiResponse.Fail("The room creator cannot leave. Dismiss the room instead.");

            member.IsActive = false;
            _db.Updateable(member).ExecuteCommand();

            return ApiResponse.Ok("Successfully left the room.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to leave room: {ex.Message}");
        }
    }

    // ==================== Helper Methods ====================

    private JoinRoomResponse MapToJoinResponse(Room room, RoomMember member, string token)
    {
        return new JoinRoomResponse
        {
            RoomId = room.Id,
            RoomCode = room.RoomCode,
            RoomAlias = room.RoomAlias ?? "",
            Status = room.Status.ToString(),
            UserToken = token,
            MemberId = member.Id,
            DisplayName = member.DisplayName,
            Role = member.Role.ToString(),
            IsCreator = member.Role == MemberRole.CREATOR,
            Members = new List<MemberInfo>()
        };
    }

    /// <summary>
    /// Convert a local date to UTC for storage.
    /// </summary>
    public static DateTime LocalDateToUtc(DateTime localDate)
    {
        return DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local).ToUniversalTime();
    }

    /// <summary>
    /// Convert a UTC date to local date.
    /// </summary>
    public static DateTime UtcDateToLocal(DateTime utcDate)
    {
        return DateTime.SpecifyKind(utcDate, DateTimeKind.Utc).ToLocalTime().Date;
    }
}
