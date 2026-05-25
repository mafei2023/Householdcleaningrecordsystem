import { get, post } from '@/utils/request'
import type { ApiResponse, NotificationListResponse } from '@/types/api'

export function getNotifications(
  page: number,
  pageSize: number,
): Promise<ApiResponse<NotificationListResponse>> {
  return get<NotificationListResponse>('/notification/list', { page, pageSize })
}

export function markRead(id: number): Promise<ApiResponse<void>> {
  return post<void>(`/notification/${id}/read`)
}

export function getUnreadCount(): Promise<ApiResponse<number>> {
  return get<number>('/notification/unread-count')
}
