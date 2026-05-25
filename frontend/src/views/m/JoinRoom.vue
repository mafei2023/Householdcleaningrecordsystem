<template>
  <div class="join-room">
    <van-nav-bar title="加入房间" left-arrow @click-left="$router.back()" />

    <div class="join-form-wrapper">
      <van-form @submit="handleJoin">
        <van-cell-group inset>
          <van-field
            v-model="roomCode"
            name="roomCode"
            label="房间码"
            placeholder="请输入房间码"
            :rules="[{ required: true, message: '请输入房间码' }]"
            clearable
            maxlength="20"
          />
          <van-field
            v-if="requirePassword"
            v-model="password"
            name="password"
            label="房间密码"
            placeholder="请输入房间密码"
            type="password"
            :rules="[{ required: true, message: '请输入房间密码' }]"
          />
          <van-field
            v-if="showDisplayName"
            v-model="displayName"
            name="displayName"
            label="显示名称"
            placeholder="请输入您的显示名称"
            :rules="[{ required: true, message: '请输入显示名称' }]"
            maxlength="20"
          />
        </van-cell-group>

        <div class="join-btn-wrapper">
          <van-button
            round
            block
            type="primary"
            native-type="submit"
            :loading="submitting"
            loading-text="加入中..."
          >
            进入房间
          </van-button>
        </div>
      </van-form>

      <div v-if="showMemberList" class="member-select-section">
        <div class="section-title">选择您的身份</div>
        <van-cell-group inset>
          <van-cell
            v-for="member in members"
            :key="member.memberId"
            :title="member.displayName"
            :label="`加入顺序: ${member.joinOrder}`"
            is-link
            @click="handleSelectMember(member)"
          />
        </van-cell-group>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { showToast, showDialog } from 'vant'
import { joinRoom, selectIdentity } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import type { MemberInfo, JoinRoomResponse } from '@/types/api'

const LAST_ROOM_CODE_KEY = 'last_room_code'

const router = useRouter()
const roomStore = useRoomStore()

const roomCode = ref('')
const password = ref('')
const displayName = ref('')
const submitting = ref(false)
const requirePassword = ref(false)
const showDisplayName = ref(false)
const showMemberList = ref(false)
const members = ref<MemberInfo[]>([])
const currentJoinResponse = ref<JoinRoomResponse | null>(null)

onMounted(() => {
  const lastCode = localStorage.getItem(LAST_ROOM_CODE_KEY)
  if (lastCode) {
    roomCode.value = lastCode
  }
})

async function handleJoin() {
  if (!roomCode.value.trim()) return

  submitting.value = true
  try {
    localStorage.setItem(LAST_ROOM_CODE_KEY, roomCode.value.trim())

    const res = await joinRoom({
      roomCode: roomCode.value.trim(),
      password: password.value || undefined,
      displayName: displayName.value || undefined,
    })

    if (!res.success) {
      if (res.message && res.message.includes('密码')) {
        requirePassword.value = true
      }
      return
    }

    const data = res.data
    currentJoinResponse.value = data

    if (data.status === 'BUILDING') {
      roomStore.setAuth(
        data.roomCode,
        data.userToken,
        data.memberId,
        data.displayName || '',
        data.role
      )

      if (data.isCreator) {
        router.replace('/m/setup')
      } else {
        showDialog({
          title: '等待中',
          message: '房间创建者正在设置房间，请稍候...',
          confirmButtonText: '好的',
        }).then(() => {
          router.replace('/m/dashboard')
        })
      }
      return
    }

    if (data.status === 'ACTIVE') {
      if (data.members && data.members.length > 0) {
        members.value = data.members
        showMemberList.value = true
      } else {
        finalizeJoin(data)
      }
    }
  } catch (e: any) {
    if (e.message && e.message.includes('密码')) {
      requirePassword.value = true
    }
  } finally {
    submitting.value = false
  }
}

async function handleSelectMember(member: MemberInfo) {
  if (member.hasPassword) {
    try {
      await showDialog({
        title: '请输入成员密码',
        message: `${member.displayName} 设置了密码保护`,
        showCancelButton: true,
        component: 'input',
        componentProps: {
          type: 'password',
          placeholder: '请输入密码',
        },
      } as any)
    } catch {
      return
    }
    showToast('密码验证暂未接入，请直接选择')
  }

  if (!currentJoinResponse.value) return

  submitting.value = true
  try {
    const res = await selectIdentity({
      roomCode: currentJoinResponse.value.roomCode,
      memberId: member.memberId,
      userToken: currentJoinResponse.value.userToken,
    })

    if (res.success) {
      const data = res.data
      roomStore.setAuth(
        data.roomCode,
        data.userToken,
        data.memberId,
        data.displayName,
        data.role
      )
      router.replace('/m/dashboard')
    }
  } finally {
    submitting.value = false
  }
}

function finalizeJoin(data: JoinRoomResponse) {
  roomStore.setAuth(
    data.roomCode,
    data.userToken,
    data.memberId,
    data.displayName || '',
    data.role
  )
  router.replace('/m/dashboard')
}
</script>

<style scoped>
.join-room {
  min-height: 100vh;
  background: var(--van-background-2);
}

.join-form-wrapper {
  padding: 24px 16px;
}

.join-btn-wrapper {
  margin: 24px 16px;
}

.member-select-section {
  margin-top: 24px;
}

.section-title {
  font-size: 14px;
  color: var(--van-gray-6);
  padding: 0 16px;
  margin-bottom: 8px;
}
</style>
