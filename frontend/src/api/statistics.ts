import { get } from '@/utils/request'
import type {
  ApiResponse,
  MemberStatsResponse,
  RoomStatsResponse,
} from '@/types/api'

export function getMyStats(): Promise<ApiResponse<MemberStatsResponse>> {
  return get<MemberStatsResponse>('/statistics/my')
}

export function getRoomStats(): Promise<ApiResponse<RoomStatsResponse>> {
  return get<RoomStatsResponse>('/statistics/room')
}

export function getMemberStatsList(): Promise<ApiResponse<MemberStatsResponse[]>> {
  return get<MemberStatsResponse[]>('/statistics/members')
}
