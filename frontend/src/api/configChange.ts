import { get, post } from '@/utils/request'
import type {
  ApiResponse,
  ConfigChangeRequest,
  ConfigVoteRequest,
  ConfigChangeResponse,
} from '@/types/api'

export function proposeChange(
  data: ConfigChangeRequest,
): Promise<ApiResponse<void>> {
  return post<void>('/config-change/propose', data)
}

export function voteConfigChange(
  voteId: number,
  data: ConfigVoteRequest,
): Promise<ApiResponse<void>> {
  return post<void>(`/config-change/${voteId}/vote`, data)
}

export function getPendingChanges(): Promise<ApiResponse<ConfigChangeResponse[]>> {
  return get<ConfigChangeResponse[]>('/config-change/pending')
}

export function getAllChanges(): Promise<ApiResponse<ConfigChangeResponse[]>> {
  return get<ConfigChangeResponse[]>('/config-change/all')
}
