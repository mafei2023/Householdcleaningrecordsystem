using HouseholdCleaning.Api.Models.Entity;
using HouseholdCleaning.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace HouseholdCleaning.Api.BackgroundServices;

public class ScheduleGeneratorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduleGeneratorService> _logger;
    private DateTime _lastMidnightCheck;

    public ScheduleGeneratorService(IServiceScopeFactory scopeFactory, ILogger<ScheduleGeneratorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _lastMidnightCheck = DateTime.Today;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ScheduleGeneratorService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.Now;

                if (now.Date > _lastMidnightCheck.Date)
                {
                    _lastMidnightCheck = now.Date;
                    _logger.LogInformation("New day detected, generating daily schedules...");
                    await GenerateDailySchedules(stoppingToken);
                }

                await ProcessDeadlineTimeouts(stoppingToken);
                await ProcessRequestTimeouts(stoppingToken);
                await ProcessConfigChangeTimeouts(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ScheduleGeneratorService execution loop");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private List<int> GetActiveRoomIds(ISqlSugarClient db)
    {
        return db.Queryable<Room>()
            .Where(r => r.Status == Models.Enum.RoomStatus.ACTIVE)
            .Select(r => r.Id)
            .ToList();
    }

    private async Task GenerateDailySchedules(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();
        var scheduleService = scope.ServiceProvider.GetRequiredService<ScheduleService>();
        var roomIds = GetActiveRoomIds(db);

        foreach (var roomId in roomIds)
        {
            try
            {
                await scheduleService.GenerateDailySchedule(roomId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate schedule for room {RoomId}", roomId);
            }
        }
    }

    private async Task ProcessDeadlineTimeouts(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();

        var activeRooms = db.Queryable<Room>()
            .Where(r => r.Status == Models.Enum.RoomStatus.ACTIVE)
            .ToList();

        foreach (var room in activeRooms)
        {
            var localNow = DateTime.Now;
            if (localNow.TimeOfDay <= room.DeadlineTime) continue;

            var localToday = DateTime.Today;
            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTodayEnd = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            var pendingSchedules = db.Queryable<CleaningSchedule>()
                .Where(s => s.RoomId == room.Id
                    && s.ScheduleDate >= utcTodayStart
                    && s.ScheduleDate < utcTodayEnd
                    && (s.Status == Models.Enum.ScheduleStatus.PENDING
                        || s.Status == Models.Enum.ScheduleStatus.IN_PROGRESS))
                .ToList();

            foreach (var schedule in pendingSchedules)
            {
                try
                {
                    db.Ado.BeginTran();

                    var items = db.Queryable<CleaningScheduleItem>()
                        .Where(i => i.ScheduleId == schedule.Id
                            && (i.Status == Models.Enum.ItemStatus.PENDING
                                || i.Status == Models.Enum.ItemStatus.SUBMITTED))
                        .ToList();

                    foreach (var item in items)
                    {
                        item.Status = Models.Enum.ItemStatus.REJECTED;
                        item.RejectedReason = "Overdue - auto rejected";
                        db.Updateable(item).WhereColumns(it => it.Version).ExecuteCommand();
                    }

                    schedule.Status = Models.Enum.ScheduleStatus.OVERDUE;
                    db.Updateable(schedule).ExecuteCommand();

                    var stats = db.Queryable<MemberStatistic>()
                        .First(s => s.RoomId == room.Id && s.MemberId == schedule.AssignedMemberId);
                    if (stats != null)
                    {
                        stats.TotalViolations++;
                        stats.UpdatedAt = DateTime.UtcNow;
                        db.Updateable(stats).ExecuteCommand();
                    }

                    var backlog = new CleaningSchedule
                    {
                        RoomId = room.Id,
                        ScheduleDate = utcTodayEnd,
                        Period = Models.Enum.PeriodType.ALL_DAY,
                        AssignedMemberId = schedule.AssignedMemberId,
                        Status = Models.Enum.ScheduleStatus.PENDING,
                        IsBacklog = true,
                        OriginalScheduleDate = schedule.ScheduleDate,
                        CreatedAt = DateTime.UtcNow
                    };
                    var backlogId = db.Insertable(backlog).ExecuteReturnIdentity();

                    var templateItems = db.Queryable<CleanItemTemplate>()
                        .Where(t => t.RoomId == room.Id && t.IsActive)
                        .ToList();

                    foreach (var tpl in templateItems)
                    {
                        db.Insertable(new CleaningScheduleItem
                        {
                            ScheduleId = backlogId,
                            ItemName = tpl.Name,
                            Source = Models.Enum.ItemSource.BACKLOG,
                            Status = Models.Enum.ItemStatus.PENDING,
                            Version = 0
                        }).ExecuteCommand();
                    }

                    db.Ado.CommitTran();
                }
                catch (Exception ex)
                {
                    db.Ado.RollbackTran();
                    _logger.LogError(ex, "Failed to process deadline timeout for schedule {ScheduleId}", schedule.Id);
                }
            }
        }
    }

    private async Task ProcessRequestTimeouts(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();
        var requestService = scope.ServiceProvider.GetRequiredService<ScheduleRequestService>();
        var roomIds = GetActiveRoomIds(db);

        foreach (var roomId in roomIds)
        {
            try
            {
                await requestService.ProcessTimeouts(roomId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process request timeouts for room {RoomId}", roomId);
            }
        }
    }

    private async Task ProcessConfigChangeTimeouts(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();
        var configChangeService = scope.ServiceProvider.GetRequiredService<ConfigChangeService>();
        var roomIds = GetActiveRoomIds(db);

        foreach (var roomId in roomIds)
        {
            try
            {
                await configChangeService.ProcessTimeouts(roomId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process config change timeouts for room {RoomId}", roomId);
            }
        }
    }
}
