export interface ApiResponse<T = any> {
  success: boolean
  data: T
  message: string
}

// Room types
export interface JoinRoomRequest {
  roomCode: string
  password?: string
  userToken?: string
  displayName?: string
}
export interface JoinRoomResponse {
  roomId: number
  roomCode: string
  roomAlias: string | null
  status: string
  userToken: string
  memberId: number
  displayName: string
  role: string
  isCreator: boolean
  members: MemberInfo[] | null
}
export interface MemberInfo {
  memberId: number
  displayName: string
  joinOrder: number
  hasPassword: boolean
}
export interface SelectIdentityRequest {
  roomCode: string
  memberId: number
  password?: string
  userToken?: string
}
export interface SetupRoomRequest {
  roomCode: string
  userToken: string
  cleanIntervalDays: number
  timeGranularity: string
  deadlineTime: string
  maxDeferDays: number
  templates: string[]
  roomPassword?: string
  roomAlias?: string
}
export interface CreateCompleteRequest { roomCode: string; userToken: string }
export interface KickMemberRequest { roomCode: string; userToken: string; targetMemberId: number }
export interface RoomInfoResponse {
  id: number; roomCode: string; roomAlias: string | null; status: string
  cleanIntervalDays: number; timeGranularity: string; deadlineTime: string
  maxDeferDays: number; createdAt: string; memberCount: number; activeMemberCount: number
}

// Schedule types
export interface TodayScheduleResponse {
  scheduleId: number; scheduleDate: string; period: string; status: string
  isBacklog: boolean; assignedMember: MemberInfo
  items: ScheduleItemResponse[]; canAudit: boolean
}
export interface ScheduleItemResponse {
  itemId: number; itemName: string; source: string; status: string
  submittedAt: string | null; approvedByName: string | null; rejectedReason: string | null
}
export interface SubmitItemRequest { userToken: string; scheduleId: number; itemId: number }
export interface SubmitAllRequest { userToken: string; scheduleId: number }
export interface AuditItemRequest { userToken: string; approved: boolean; reason?: string }
export interface CalendarDayResponse {
  date: string; scheduleId: number | null; status: string | null
  assignedMemberName: string | null; isBacklog: boolean; hasPause: boolean
  itemCount: number; completedCount: number
}
export interface CalendarResponse { year: number; month: number; days: CalendarDayResponse[] }

// Request types
export interface CreateScheduleRequest {
  roomCode: string; userToken: string; requestType: string
  originalScheduleId?: number; targetDate?: string; targetMemberId?: number; reason?: string
}
export interface VoteRequest { roomCode: string; userToken: string; vote: string }
export interface ScheduleRequestResponse {
  id: number; requestType: string; requesterName: string
  originalScheduleDate: string | null; targetDate: string | null
  targetMemberName: string | null; reason: string | null; status: string
  createdAt: string; votes: VoteInfo[]
}
export interface VoteInfo { voterName: string; vote: string | null; votedAt: string | null }

// Pause types
export interface CreatePauseRequest { roomCode: string; userToken: string; startDate: string; endDate: string }
export interface PauseVoteRequest { roomCode: string; userToken: string; vote: string }
export interface VacationPauseResponse {
  id: number; startDate: string; endDate: string; status: string
  createdAt: string; requesterName: string; votes: VoteInfo[]
}

// Config change types
export interface ConfigChangeRequest { roomCode: string; userToken: string; changeType: string; changeDetail: any }
export interface ConfigVoteRequest { roomCode: string; userToken: string; vote: string }
export interface ConfigChangeResponse {
  id: number; changeType: string; changeDetail: any; status: string
  proposerName: string; createdAt: string; votes: VoteInfo[]
}

// Notification types
export interface NotificationResponse {
  id: number; type: string; title: string; content: string | null
  isRead: boolean; createdAt: string
}
export interface NotificationListResponse {
  total: number; unreadCount: number; items: NotificationResponse[]
}

// Statistics types
export interface MemberStatsResponse {
  memberId: number; displayName: string; totalCompleted: number
  totalViolations: number; totalAuditCount: number; totalRejectedCount: number
  totalLeaveCount: number
}
export interface RoomStatsResponse {
  totalScheduleDays: number; totalViolations: number; totalCompleted: number
  itemStats: ItemStatInfo[]
}
export interface ItemStatInfo { itemName: string; totalAssigned: number; totalCompleted: number; completionRate: number }

// Template types
export interface AddTemplateRequest { roomCode: string; userToken: string; names: string[] }
export interface TemplateResponse { id: number; name: string; isActive: boolean; createdAt: string }
