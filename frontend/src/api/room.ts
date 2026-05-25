import { post, get } from '@/utils/request'
import type {
  ApiResponse,
  JoinRoomRequest,
  JoinRoomResponse,
  SelectIdentityRequest,
  SetupRoomRequest,
  CreateCompleteRequest,
  KickMemberRequest,
  RoomInfoResponse,
} from '@/types/api'

export function joinRoom(data: JoinRoomRequest): Promise<ApiResponse<JoinRoomResponse>> {
  return post<JoinRoomResponse>('/room/join', data)
}

export function selectIdentity(data: SelectIdentityRequest): Promise<ApiResponse<JoinRoomResponse>> {
  return post<JoinRoomResponse>('/room/select-identity', data)
}

export function setupRoom(data: SetupRoomRequest): Promise<ApiResponse<void>> {
  return post<void>('/room/setup', data)
}

export function completeCreation(data: CreateCompleteRequest): Promise<ApiResponse<void>> {
  return post<void>('/room/complete-creation', data)
}

export function kickMember(data: KickMemberRequest): Promise<ApiResponse<void>> {
  return post<void>('/room/kick', data)
}

export function getRoomInfo(roomCode: string): Promise<ApiResponse<RoomInfoResponse>> {
  return get<RoomInfoResponse>(`/room/${roomCode}/info`)
}

export function leaveRoom(roomCode: string, userToken: string): Promise<ApiResponse<void>> {
  return post<void>(`/room/${roomCode}/leave`, { userToken })
}

export function dismissRoom(roomCode: string, userToken: string): Promise<ApiResponse<void>> {
  return post<void>(`/room/${roomCode}/dismiss`, { userToken })
}
