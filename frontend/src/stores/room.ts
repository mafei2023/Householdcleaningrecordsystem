import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import type { RoomInfoResponse } from '@/types/api'
import { setToken, clearToken } from '@/utils/storage'

export const useRoomStore = defineStore(
  'room',
  () => {
    const roomCode = ref('')
    const userToken = ref('')
    const memberId = ref<number | null>(null)
    const displayName = ref('')
    const role = ref('')
    const roomInfo = ref<RoomInfoResponse | null>(null)

    const isLoggedIn = computed(() => !!roomCode.value && !!userToken.value)

    const isCreator = computed(() => role.value === 'CREATOR')

    const authHeader = computed(() => `Bearer ${roomCode.value}:${userToken.value}`)

    function setAuth(
      newRoomCode: string,
      newUserToken: string,
      newMemberId: number | null,
      newDisplayName: string,
      newRole: string,
    ) {
      roomCode.value = newRoomCode
      userToken.value = newUserToken
      memberId.value = newMemberId
      displayName.value = newDisplayName
      role.value = newRole

      setToken(
        newRoomCode,
        newUserToken,
        newMemberId ?? 0,
        newDisplayName,
        newRole,
      )
    }

    function setRoomInfo(info: RoomInfoResponse) {
      roomInfo.value = info
    }

    function clearAuth() {
      roomCode.value = ''
      userToken.value = ''
      memberId.value = null
      displayName.value = ''
      role.value = ''
      roomInfo.value = null

      clearToken()
    }

    return {
      roomCode,
      userToken,
      memberId,
      displayName,
      role,
      roomInfo,
      isLoggedIn,
      isCreator,
      authHeader,
      setAuth,
      setRoomInfo,
      clearAuth,
    }
  },
  {
    persist: {
      key: 'room-store',
    },
  },
)
