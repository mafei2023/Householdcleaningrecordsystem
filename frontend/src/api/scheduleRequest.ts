import { get, post } from '@/utils/request'
import type {
  ApiResponse,
  CreateScheduleRequest,
  VoteRequest,
  ScheduleRequestResponse,
} from '@/types/api'

export function createRequest(
  data: CreateScheduleRequest,
): Promise<ApiResponse<void>> {
  return post<void>('/schedule-request/create', data)
}

export function voteRequest(
  requestId: number,
  data: VoteRequest,
): Promise<ApiResponse<void>> {
  return post<void>(`/schedule-request/${requestId}/vote`, data)
}

export function getPendingRequests(): Promise<ApiResponse<ScheduleRequestResponse[]>> {
  return get<ScheduleRequestResponse[]>('/schedule-request/pending')
}

export function getMyRequests(): Promise<ApiResponse<ScheduleRequestResponse[]>> {
  return get<ScheduleRequestResponse[]>('/schedule-request/my')
}
