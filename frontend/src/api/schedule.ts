import { get, post } from '@/utils/request'
import type {
  ApiResponse,
  TodayScheduleResponse,
  AuditItemRequest,
  CalendarResponse,
} from '@/types/api'

export function getTodaySchedule(): Promise<ApiResponse<TodayScheduleResponse>> {
  return get<TodayScheduleResponse>('/schedule/today')
}

export function submitItem(
  scheduleId: number,
  itemId: number,
  userToken: string,
): Promise<ApiResponse<void>> {
  return post<void>('/schedule/submit-item', {
    scheduleId,
    itemId,
    userToken,
  })
}

export function submitAll(
  scheduleId: number,
  userToken: string,
): Promise<ApiResponse<void>> {
  return post<void>('/schedule/submit-all', {
    scheduleId,
    userToken,
  })
}

export function auditItem(
  itemId: number,
  data: AuditItemRequest,
): Promise<ApiResponse<void>> {
  return post<void>(`/schedule/audit-item/${itemId}`, data)
}

export function auditAll(
  scheduleId: number,
  data: AuditItemRequest,
): Promise<ApiResponse<void>> {
  return post<void>(`/schedule/audit-all/${scheduleId}`, data)
}

export function getCalendar(
  year: number,
  month: number,
): Promise<ApiResponse<CalendarResponse>> {
  return get<CalendarResponse>('/schedule/calendar', { year, month })
}
