import { get, post } from '@/utils/request'
import type {
  ApiResponse,
  CreatePauseRequest,
  PauseVoteRequest,
  VacationPauseResponse,
} from '@/types/api'

export function createPause(
  data: CreatePauseRequest,
): Promise<ApiResponse<void>> {
  return post<void>('/vacation-pause/create', data)
}

export function votePause(
  pauseId: number,
  data: PauseVoteRequest,
): Promise<ApiResponse<void>> {
  return post<void>(`/vacation-pause/${pauseId}/vote`, data)
}

export function getActivePauses(): Promise<ApiResponse<VacationPauseResponse[]>> {
  return get<VacationPauseResponse[]>('/vacation-pause/active')
}

export function getAllPauses(): Promise<ApiResponse<VacationPauseResponse[]>> {
  return get<VacationPauseResponse[]>('/vacation-pause/all')
}
