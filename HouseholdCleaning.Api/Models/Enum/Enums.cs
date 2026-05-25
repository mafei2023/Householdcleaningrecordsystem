namespace HouseholdCleaning.Api.Models.Enum;

public enum RoomStatus
{
    BUILDING,
    ACTIVE,
    DISMISSED
}

public enum TimeGranularity
{
    DAY,
    HALF_DAY
}

public enum ScheduleStatus
{
    PENDING,
    IN_PROGRESS,
    COMPLETED,
    OVERDUE,
    CANCELLED,
    DEFERRED
}

public enum PeriodType
{
    ALL_DAY,
    MORNING,
    AFTERNOON
}

public enum ItemSource
{
    PERMANENT,
    TEMPORARY,
    BACKLOG
}

public enum ItemStatus
{
    PENDING,
    SUBMITTED,
    APPROVED,
    REJECTED
}

public enum MemberRole
{
    CREATOR,
    MEMBER
}

public enum RequestType
{
    LEAVE,
    DEFER,
    SWAP,
    ADVANCE
}

public enum RequestStatus
{
    PENDING,
    APPROVED,
    REJECTED,
    EXPIRED
}

public enum VoteType
{
    AGREE,
    DISAGREE,
    TIMEOUT
}

public enum PauseStatus
{
    PENDING,
    ACTIVE,
    REJECTED,
    EXPIRED
}

public enum ChangeType
{
    ADD_TEMPLATE,
    REMOVE_TEMPLATE,
    UPDATE_TEMPLATE,
    UPDATE_DEADLINE,
    UPDATE_PASSWORD,
    UPDATE_ALIAS,
    DISMISS_ROOM
}

public enum ConfigChangeStatus
{
    PENDING,
    APPROVED,
    REJECTED,
    EXPIRED
}

public enum NotificationType
{
    NEW_SCHEDULE,
    TASK_ASSIGN,
    AUDIT_RESULT,
    AUDIT_REQUEST,
    PERM_TASK_VOTE,
    VIOLATION,
    SCHEDULE_REQ_VOTE,
    PAUSE_VOTE
}
