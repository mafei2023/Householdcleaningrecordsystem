using HouseholdCleaning.Api.Models.Dto;
using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Models.Enum;
using SqlSugar;

namespace HouseholdCleaning.Api.Services;

public class ScheduleService
{
    private readonly ISqlSugarClient _db;
    private readonly NotificationService _notificationService;

    public ScheduleService(ISqlSugarClient db, NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    /// <summary>
    /// Get today's cleaning schedule for the room that the member belongs to.
    /// </summary>
    public ApiResponse<TodayScheduleResponse> GetTodaySchedule(int roomId, int memberId)
    {
        try
        {
            var localToday = DateTime.Today;
            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTodayEnd = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            var schedule = _db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == roomId
                    && s.ScheduleDate >= utcTodayStart
                    && s.ScheduleDate < utcTodayEnd)
                .First();

            if (schedule == null)
            {
                return ApiResponse<TodayScheduleResponse>.Fail("No schedule found for today.");
            }

            var items = _db.Queryable<CleaningScheduleItem>()
                .Where(i => i.ScheduleId == schedule.Id)
                .ToList();

            var assignedMember = _db.Queryable<RoomMember>()
                .First(m => m.Id == schedule.AssignedMemberId);

            var room = _db.Queryable<Room>().InSingle(schedule.RoomId);

            // Can audit: current user is NOT the assigned member AND room is ACTIVE
            bool canAudit = memberId != schedule.AssignedMemberId && room.Status == RoomStatus.ACTIVE;

            var itemResponses = items.Select(i =>
            {
                string? approvedByName = null;
                if (i.ApprovedBy.HasValue)
                {
                    var approver = _db.Queryable<RoomMember>().First(m => m.Id == i.ApprovedBy.Value);
                    approvedByName = approver?.DisplayName;
                }

                return new ScheduleItemResponse
                {
                    ItemId = i.Id,
                    ItemName = i.ItemName,
                    Source = i.Source.ToString(),
                    Status = i.Status.ToString(),
                    SubmittedAt = i.SubmittedAt,
                    ApprovedByName = approvedByName,
                    RejectedReason = i.RejectedReason
                };
            }).ToList();

            var response = new TodayScheduleResponse
            {
                ScheduleId = schedule.Id,
                ScheduleDate = localToday.ToString("yyyy-MM-dd"),
                Period = schedule.Period.ToString(),
                Status = schedule.Status.ToString(),
                IsBacklog = schedule.IsBacklog,
                AssignedMember = assignedMember != null ? new MemberInfo
                {
                    MemberId = assignedMember.Id,
                    DisplayName = assignedMember.DisplayName,
                    JoinOrder = assignedMember.JoinOrder,
                    HasPassword = !string.IsNullOrEmpty(assignedMember.PasswordHash)
                } : null,
                Items = itemResponses,
                CanAudit = canAudit
            };

            return ApiResponse<TodayScheduleResponse>.Ok(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<TodayScheduleResponse>.Fail($"Failed to get today's schedule: {ex.Message}");
        }
    }

    /// <summary>
    /// Submit a single cleaning item. Uses optimistic locking on item Version.
    /// </summary>
    public ApiResponse SubmitItem(SubmitItemRequest request, int memberId)
    {
        try
        {
            var item = _db.Queryable<CleaningScheduleItem>().InSingle(request.ItemId);
            if (item == null)
                return ApiResponse.Fail("Schedule item not found.");

            var schedule = _db.Queryable<CleaningSchedule>().InSingle(item.ScheduleId);
            if (schedule == null)
                return ApiResponse.Fail("Schedule not found.");

            if (schedule.AssignedMemberId != memberId)
                return ApiResponse.Fail("Only the assigned member can submit items.");

            if (item.Status != ItemStatus.PENDING)
                return ApiResponse.Fail($"Item is already in {item.Status} status.");

            var oldVersion = item.Version;

            item.Status = ItemStatus.SUBMITTED;
            item.SubmittedAt = DateTime.UtcNow;

            var updated = _db.Updateable(item)
                .WhereColumns(it => it.Version)
                .ExecuteCommand();

            if (updated == 0)
                return ApiResponse.Fail("Item has been modified by another user. Please refresh and try again.");

            // Update schedule status to IN_PROGRESS if it was PENDING
            if (schedule.Status == ScheduleStatus.PENDING)
            {
                schedule.Status = ScheduleStatus.IN_PROGRESS;
                _db.Updateable(schedule).ExecuteCommand();
            }

            return ApiResponse.Ok("Item submitted successfully.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to submit item: {ex.Message}");
        }
    }

    /// <summary>
    /// Submit all PENDING items for today's schedule in a batch transaction.
    /// </summary>
    public ApiResponse SubmitAll(SubmitAllRequest request, int memberId)
    {
        try
        {
            var schedule = _db.Queryable<CleaningSchedule>().InSingle(request.ScheduleId);
            if (schedule == null)
                return ApiResponse.Fail("Schedule not found.");

            if (schedule.AssignedMemberId != memberId)
                return ApiResponse.Fail("Only the assigned member can submit items.");

            var pendingItems = _db.Queryable<CleaningScheduleItem>()
                .Where(i => i.ScheduleId == request.ScheduleId && i.Status == ItemStatus.PENDING)
                .ToList();

            if (pendingItems.Count == 0)
                return ApiResponse.Fail("No pending items to submit.");

            _db.Ado.BeginTran();

            try
            {
                var now = DateTime.UtcNow;

                foreach (var item in pendingItems)
                {
                    item.Status = ItemStatus.SUBMITTED;
                    item.SubmittedAt = now;

                    _db.Updateable(item)
                        .WhereColumns(it => it.Version)
                        .ExecuteCommand();
                }

                // Update schedule status to IN_PROGRESS if needed
                if (schedule.Status == ScheduleStatus.PENDING)
                {
                    schedule.Status = ScheduleStatus.IN_PROGRESS;
                    _db.Updateable(schedule).ExecuteCommand();
                }

                _db.Ado.CommitTran();

                return ApiResponse.Ok($"{pendingItems.Count} items submitted successfully.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to submit all items: {ex.Message}");
        }
    }

    /// <summary>
    /// Audit a single schedule item. Auditor must NOT be the assigned member.
    /// Uses optimistic locking on item Version.
    /// </summary>
    public ApiResponse AuditItem(int itemId, AuditItemRequest request, int auditorMemberId)
    {
        try
        {
            var item = _db.Queryable<CleaningScheduleItem>().InSingle(itemId);
            if (item == null)
                return ApiResponse.Fail("Schedule item not found.");

            var schedule = _db.Queryable<CleaningSchedule>().InSingle(item.ScheduleId);
            if (schedule == null)
                return ApiResponse.Fail("Schedule not found.");

            // Auditor must NOT be the assigned member
            if (schedule.AssignedMemberId == auditorMemberId)
                return ApiResponse.Fail("The assigned member cannot audit their own items.");

            if (item.Status != ItemStatus.SUBMITTED)
                return ApiResponse.Fail($"Item must be in SUBMITTED status to audit. Current: {item.Status}.");

            var oldVersion = item.Version;

            if (request.Approved)
            {
                item.Status = ItemStatus.APPROVED;
                item.ApprovedBy = auditorMemberId;
            }
            else
            {
                item.Status = ItemStatus.REJECTED;
                item.RejectedReason = request.Reason;
                item.ApprovedBy = auditorMemberId;
            }

            var updated = _db.Updateable(item)
                .WhereColumns(it => it.Version)
                .ExecuteCommand();

            if (updated == 0)
                return ApiResponse.Fail("Item has been modified by another user. Please refresh and try again.");

            // Update auditor stats
            UpdateAuditStats(auditorMemberId, item.ScheduleId);

            if (!request.Approved)
            {
                // Update assigned member's rejection count
                UpdateRejectedStats(schedule.AssignedMemberId, item.ScheduleId);
            }

            // Send notification
            _notificationService.CreateRoomNotifications(schedule.RoomId,
                request.Approved ? NotificationType.AUDIT_RESULT : NotificationType.AUDIT_RESULT,
                request.Approved ? "Item Approved" : "Item Rejected",
                request.Approved
                    ? $"'{item.ItemName}' was approved."
                    : $"'{item.ItemName}' was rejected. Reason: {request.Reason ?? "N/A"}");

            // Check if all items are now completed
            CheckScheduleCompletion(schedule);

            return ApiResponse.Ok(request.Approved ? "Item approved." : "Item rejected.");
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to audit item: {ex.Message}");
        }
    }

    /// <summary>
    /// Audit all SUBMITTED items in a schedule. Either approve all or reject all.
    /// </summary>
    public ApiResponse AuditAll(int scheduleId, AuditItemRequest request, int auditorMemberId)
    {
        try
        {
            var schedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleId);
            if (schedule == null)
                return ApiResponse.Fail("Schedule not found.");

            if (schedule.AssignedMemberId == auditorMemberId)
                return ApiResponse.Fail("The assigned member cannot audit their own items.");

            var submittedItems = _db.Queryable<CleaningScheduleItem>()
                .Where(i => i.ScheduleId == scheduleId && i.Status == ItemStatus.SUBMITTED)
                .ToList();

            if (submittedItems.Count == 0)
                return ApiResponse.Fail("No submitted items to audit.");

            _db.Ado.BeginTran();

            try
            {
                var now = DateTime.UtcNow;

                foreach (var item in submittedItems)
                {
                    item.ApprovedBy = auditorMemberId;

                    if (request.Approved)
                    {
                        item.Status = ItemStatus.APPROVED;
                    }
                    else
                    {
                        item.Status = ItemStatus.REJECTED;
                        item.RejectedReason = request.Reason;
                    }

                    _db.Updateable(item)
                        .WhereColumns(it => it.Version)
                        .ExecuteCommand();
                }

                // Update auditor stats
                UpdateAuditStats(auditorMemberId, scheduleId);

                if (!request.Approved)
                {
                    UpdateRejectedStats(schedule.AssignedMemberId, scheduleId);
                }

                if (request.Approved)
                {
                    schedule.Status = ScheduleStatus.COMPLETED;
                    _db.Updateable(schedule).ExecuteCommand();

                    // Increment assignee's total_completed
                    var stats = _db.Queryable<MemberStatistic>()
                        .First(s => s.RoomId == schedule.RoomId && s.MemberId == schedule.AssignedMemberId);
                    if (stats != null)
                    {
                        stats.TotalCompleted++;
                        stats.UpdatedAt = DateTime.UtcNow;
                        _db.Updateable(stats).ExecuteCommand();
                    }
                }
                else
                {
                    // Rejected — but we may still have items to re-submit so keep IN_PROGRESS
                    // Only check completion after individual re-submissions
                }

                _db.Ado.CommitTran();

                // Send notification
                _notificationService.CreateRoomNotifications(schedule.RoomId,
                    request.Approved ? NotificationType.AUDIT_RESULT : NotificationType.AUDIT_RESULT,
                    request.Approved ? "All Items Approved" : "All Items Rejected",
                    request.Approved
                        ? $"All {submittedItems.Count} items were approved."
                        : $"All {submittedItems.Count} items were rejected. Reason: {request.Reason ?? "N/A"}");

                return ApiResponse.Ok(request.Approved
                    ? $"All {submittedItems.Count} items approved. Schedule completed."
                    : $"All {submittedItems.Count} items rejected.");
            }
            catch
            {
                _db.Ado.RollbackTran();
                throw;
            }
        }
        catch (Exception ex)
        {
            return ApiResponse.Fail($"Failed to audit all items: {ex.Message}");
        }
    }

    /// <summary>
    /// Get calendar view for a specific month, showing all days with schedule and pause info.
    /// </summary>
    public ApiResponse<CalendarResponse> GetCalendar(int roomId, int year, int month)
    {
        try
        {
            var firstDay = new DateTime(year, month, 1);
            var lastDay = firstDay.AddMonths(1).AddDays(-1);

            var utcStart = DateTime.SpecifyKind(firstDay, DateTimeKind.Local).ToUniversalTime();
            var utcEnd = DateTime.SpecifyKind(lastDay.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            var schedules = _db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == roomId
                    && s.ScheduleDate >= utcStart
                    && s.ScheduleDate < utcEnd)
                .ToList();

            var pauses = _db.Queryable<VacationPause>()
                .Where(p => p.RoomId == roomId
                    && p.Status == PauseStatus.ACTIVE)
                .ToList();

            var memberIds = schedules.Select(s => s.AssignedMemberId).Distinct().ToList();
            var members = _db.Queryable<RoomMember>().In(memberIds).ToList();

            var days = new List<CalendarDayResponse>();
            for (int d = 1; d <= lastDay.Day; d++)
            {
                var localDate = new DateTime(year, month, d);
                var localDateStr = localDate.ToString("yyyy-MM-dd");
                var utcDate = DateTime.SpecifyKind(localDate, DateTimeKind.Local).ToUniversalTime();

                var daySchedule = schedules.FirstOrDefault(s => s.ScheduleDate.Date == utcDate.Date);

                var memberName = "";
                if (daySchedule != null)
                {
                    var m = members.FirstOrDefault(x => x.Id == daySchedule.AssignedMemberId);
                    memberName = m?.DisplayName ?? "";
                }

                var itemCount = 0;
                var completedCount = 0;
                if (daySchedule != null)
                {
                    var items = _db.Queryable<CleaningScheduleItem>()
                        .Where(i => i.ScheduleId == daySchedule.Id)
                        .ToList();
                    itemCount = items.Count;
                    completedCount = items.Count(i => i.Status == ItemStatus.APPROVED);
                }

                var hasPause = pauses.Any(p =>
                {
                    var pauseStart = DateTime.SpecifyKind(p.StartDate, DateTimeKind.Utc).ToLocalTime().Date;
                    var pauseEnd = DateTime.SpecifyKind(p.EndDate, DateTimeKind.Utc).ToLocalTime().Date;
                    return localDate >= pauseStart && localDate <= pauseEnd;
                });

                days.Add(new CalendarDayResponse
                {
                    Date = localDateStr,
                    ScheduleId = daySchedule?.Id,
                    Status = daySchedule?.Status.ToString() ?? "",
                    AssignedMemberName = memberName,
                    IsBacklog = daySchedule?.IsBacklog ?? false,
                    HasPause = hasPause,
                    ItemCount = itemCount,
                    CompletedCount = completedCount
                });
            }

            return ApiResponse<CalendarResponse>.Ok(new CalendarResponse
            {
                Year = year,
                Month = month,
                Days = days
            });
        }
        catch (Exception ex)
        {
            return ApiResponse<CalendarResponse>.Fail($"Failed to get calendar: {ex.Message}");
        }
    }

    /// <summary>
    /// Generate today's daily cleaning schedule. Called by background service or lazily.
    /// Checks for existing schedule, determines assignee considering backlog and vacation pauses.
    /// </summary>
    public async Task GenerateDailySchedule(int roomId)
    {
        try
        {
            var room = _db.Queryable<Room>().InSingle(roomId);
            if (room == null || room.Status != RoomStatus.ACTIVE)
                return;

            var localToday = DateTime.Today;
            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTodayEnd = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            // Check if today's schedule already exists
            var existingSchedule = _db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == roomId
                    && s.ScheduleDate >= utcTodayStart
                    && s.ScheduleDate < utcTodayEnd
                    && !s.IsBacklog)
                .First();

            if (existingSchedule != null)
                return;

            // Check if today is paused
            var activePauses = _db.Queryable<VacationPause>()
                .Where(p => p.RoomId == roomId && p.Status == PauseStatus.ACTIVE)
                .ToList();

            var isPaused = activePauses.Any(p =>
            {
                var pauseStart = DateTime.SpecifyKind(p.StartDate, DateTimeKind.Utc).ToLocalTime().Date;
                var pauseEnd = DateTime.SpecifyKind(p.EndDate, DateTimeKind.Utc).ToLocalTime().Date;
                return localToday >= pauseStart && localToday <= pauseEnd;
            });

            if (isPaused)
                return; // Don't create schedules on paused days

            var activeMembers = _db.Queryable<RoomMember>()
                .Where(m => m.RoomId == roomId && m.IsActive)
                .OrderBy(m => m.JoinOrder)
                .ToList();

            if (activeMembers.Count == 0)
                return;

            var templates = _db.Queryable<CleanItemTemplate>()
                .Where(t => t.RoomId == roomId && t.IsActive)
                .ToList();

            if (templates.Count == 0)
                return;

            // Determine assigned member: check for backlog members first
            int assignedMemberId = DetermineAssignee(roomId, activeMembers, localToday, activePauses);

            _db.Ado.BeginTran();

            try
            {
                var schedule = new CleaningSchedule
                {
                    RoomId = roomId,
                    ScheduleDate = utcTodayStart,
                    Period = PeriodType.ALL_DAY,
                    AssignedMemberId = assignedMemberId,
                    Status = ScheduleStatus.PENDING,
                    IsBacklog = false,
                    CreatedAt = DateTime.UtcNow
                };

                long scheduleId = _db.Insertable(schedule).ExecuteReturnSnowflakeId();
                schedule.Id = (int)scheduleId;

                // Create items from templates
                var items = templates.Select(t => new CleaningScheduleItem
                {
                    ScheduleId = schedule.Id,
                    ItemName = t.Name,
                    Source = ItemSource.PERMANENT,
                    Status = ItemStatus.PENDING,
                    Version = 0
                }).ToList();

                _db.Insertable(items).ExecuteCommand();

                // Create BACKLOG items for any unfinished backlog from prior days
                CreateBacklogItems(roomId, assignedMemberId, schedule.Id);

                _db.Ado.CommitTran();

                // Send notification to assigned member
                _notificationService.CreateNotification(roomId, assignedMemberId,
                    NotificationType.TASK_ASSIGN,
                    "New Cleaning Task",
                    $"You have been assigned cleaning tasks for {localToday:yyyy-MM-dd}.");
            }
            catch
            {
                _db.Ado.RollbackTran();
            }
        }
        catch
        {
            // Log silently; background generation failures should not crash
        }
    }

    // ==================== Private Helpers ====================

    /// <summary>
    /// Determine which member should be assigned to today's schedule.
    /// Checks for members with unfinished backlog first, then normal round-robin rotation.
    /// </summary>
    private int DetermineAssignee(int roomId, List<RoomMember> activeMembers, DateTime localToday, List<VacationPause> activePauses)
    {
        // 1. Check for members with unfinished backlog from prior days
        var utcLocalTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();

        var backlogMembers = _db.Queryable<CleaningSchedule>()
            .Where(s => s.RoomId == roomId
                && s.IsBacklog
                && s.ScheduleDate < utcLocalTodayStart
                && s.Status != ScheduleStatus.COMPLETED
                && s.Status != ScheduleStatus.CANCELLED)
            .Select(s => s.AssignedMemberId)
            .Distinct()
            .ToList();

        if (backlogMembers.Count > 0)
        {
            // Pick the first active backlog member who is not on vacation
            foreach (var memberId in backlogMembers)
            {
                if (activeMembers.Any(m => m.Id == memberId) && !IsMemberOnPause(memberId, localToday, activeMembers))
                {
                    return memberId;
                }
            }
        }

        // 2. Normal round-robin: find last scheduled non-backlog member
        var lastSchedule = _db.Queryable<CleaningSchedule>()
            .Where(s => s.RoomId == roomId
                && !s.IsBacklog
                && s.ScheduleDate < utcLocalTodayStart)
            .OrderBy(s => s.ScheduleDate, OrderByType.Desc)
            .First();

        int nextIndex;
        if (lastSchedule != null)
        {
            // Find the index of last assigned member in the activeMembers list
            var lastMemberIndex = activeMembers.FindIndex(m => m.Id == lastSchedule.AssignedMemberId);
            if (lastMemberIndex >= 0)
            {
                nextIndex = (lastMemberIndex + 1) % activeMembers.Count;
            }
            else
            {
                nextIndex = 0;
            }
        }
        else
        {
            nextIndex = 0;
        }

        // Skip members on vacation pause (check up to full rotation)
        for (int i = 0; i < activeMembers.Count; i++)
        {
            int candidateIndex = (nextIndex + i) % activeMembers.Count;
            var candidate = activeMembers[candidateIndex];

            if (!IsMemberOnPause(candidate.Id, localToday, activeMembers))
            {
                return candidate.Id;
            }
        }

        // All members on pause — just return first
        return activeMembers[0].Id;
    }

    /// <summary>
    /// Check if a member is on vacation pause for a given date.
    /// </summary>
    private bool IsMemberOnPause(int memberId, DateTime date, List<RoomMember> activeMembers)
    {
        // For simplicity: check all active pauses — vacation pauses are room-wide.
        // Individual member pauses would need additional data.
        // Currently the VacationPause entity doesn't have a member_id, so pauses are room-wide.
        return false;
    }

    /// <summary>
    /// Create BACKLOG items from unfinished prior-day schedules for the same assignee.
    /// </summary>
    private void CreateBacklogItems(int roomId, int memberId, int currentScheduleId)
    {
        var localToday = DateTime.Today;
        var utcLocalTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();

        // Find unfinished schedules assigned to this member from prior days
        var unfinishedSchedules = _db.Queryable<CleaningSchedule>()
            .Where(s => s.RoomId == roomId
                && s.AssignedMemberId == memberId
                && s.ScheduleDate < utcLocalTodayStart
                && s.Status != ScheduleStatus.COMPLETED
                && s.Status != ScheduleStatus.CANCELLED
                && !s.IsBacklog)
            .ToList();

        foreach (var unfinished in unfinishedSchedules)
        {
            var pendingOrSubmittedItems = _db.Queryable<CleaningScheduleItem>()
                .Where(i => i.ScheduleId == unfinished.Id
                    && (i.Status == ItemStatus.PENDING || i.Status == ItemStatus.SUBMITTED))
                .ToList();

            foreach (var item in pendingOrSubmittedItems)
            {
                var backlogItem = new CleaningScheduleItem
                {
                    ScheduleId = currentScheduleId,
                    ItemName = $"[Backlog from {DateTime.SpecifyKind(unfinished.ScheduleDate, DateTimeKind.Utc).ToLocalTime():yyyy-MM-dd}] {item.ItemName}",
                    Source = ItemSource.BACKLOG,
                    Status = ItemStatus.PENDING,
                    Version = 0
                };

                _db.Insertable(backlogItem).ExecuteCommand();
            }

            // Mark unfinished schedules as OVERDUE
            if (unfinished.Status != ScheduleStatus.OVERDUE)
            {
                unfinished.Status = ScheduleStatus.OVERDUE;
                _db.Updateable(unfinished).ExecuteCommand();
            }
        }
    }

    /// <summary>
    /// Check if all items in a schedule are APPROVED, and mark schedule COMPLETED if so.
    /// </summary>
    private void CheckScheduleCompletion(CleaningSchedule schedule)
    {
        var allItems = _db.Queryable<CleaningScheduleItem>()
            .Where(i => i.ScheduleId == schedule.Id)
            .ToList();

        if (allItems.Count == 0)
            return;

        if (allItems.All(i => i.Status == ItemStatus.APPROVED))
        {
            schedule.Status = ScheduleStatus.COMPLETED;
            _db.Updateable(schedule).ExecuteCommand();

            // Increment assignee's total_completed
            var stats = _db.Queryable<MemberStatistic>()
                .First(s => s.RoomId == schedule.RoomId && s.MemberId == schedule.AssignedMemberId);
            if (stats != null)
            {
                stats.TotalCompleted++;
                stats.UpdatedAt = DateTime.UtcNow;
                _db.Updateable(stats).ExecuteCommand();
            }
        }
    }

    /// <summary>
    /// Update audit count for the auditor member.
    /// </summary>
    private void UpdateAuditStats(int auditorMemberId, int scheduleId)
    {
        var schedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleId);
        if (schedule == null) return;

        var stats = _db.Queryable<MemberStatistic>()
            .First(s => s.RoomId == schedule.RoomId && s.MemberId == auditorMemberId);

        if (stats == null)
        {
            stats = new MemberStatistic
            {
                RoomId = schedule.RoomId,
                MemberId = auditorMemberId,
                TotalCompleted = 0,
                TotalViolations = 0,
                TotalAuditCount = 1,
                TotalRejectedCount = 0,
                TotalLeaveCount = 0,
                UpdatedAt = DateTime.UtcNow
            };
            _db.Insertable(stats).ExecuteCommand();
        }
        else
        {
            stats.TotalAuditCount++;
            stats.UpdatedAt = DateTime.UtcNow;
            _db.Updateable(stats).ExecuteCommand();
        }
    }

    /// <summary>
    /// Update rejected count for the assigned member.
    /// </summary>
    private void UpdateRejectedStats(int memberId, int scheduleId)
    {
        var schedule = _db.Queryable<CleaningSchedule>().InSingle(scheduleId);
        if (schedule == null) return;

        var stats = _db.Queryable<MemberStatistic>()
            .First(s => s.RoomId == schedule.RoomId && s.MemberId == memberId);

        if (stats == null)
        {
            stats = new MemberStatistic
            {
                RoomId = schedule.RoomId,
                MemberId = memberId,
                TotalCompleted = 0,
                TotalViolations = 0,
                TotalAuditCount = 0,
                TotalRejectedCount = 1,
                TotalLeaveCount = 0,
                UpdatedAt = DateTime.UtcNow
            };
            _db.Insertable(stats).ExecuteCommand();
        }
        else
        {
            stats.TotalRejectedCount++;
            stats.UpdatedAt = DateTime.UtcNow;
            _db.Updateable(stats).ExecuteCommand();
        }
    }
}
