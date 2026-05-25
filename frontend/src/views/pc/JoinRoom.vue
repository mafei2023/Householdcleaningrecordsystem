<template>
  <div class="join-room-page">
    <el-card class="join-card" shadow="hover">
      <template #header>
        <div class="card-header">
          <el-icon :size="24" color="#409eff"><HomeFilled /></el-icon>
          <span class="card-title">进入房间</span>
        </div>
      </template>

      <!-- Step 1: Enter room code -->
      <el-form
        ref="formRef"
        :model="form"
        :rules="rules"
        label-position="top"
        @submit.prevent="handleJoinRoom"
        v-loading="loading"
      >
        <el-form-item label="房间号" prop="roomCode">
          <el-input
            v-model="form.roomCode"
            placeholder="请输入房间号"
            size="large"
            clearable
            :prefix-icon="Key"
            maxlength="20"
          />
        </el-form-item>

        <el-form-item label="房间密码" prop="password" v-if="showPassword">
          <el-input
            v-model="form.password"
            placeholder="请输入房间密码（可选）"
            size="large"
            type="password"
            show-password
            :prefix-icon="Lock"
          />
        </el-form-item>

        <el-form-item label="显示名称" prop="displayName" v-if="showNameInput">
          <el-input
            v-model="form.displayName"
            placeholder="请输入你的显示名称"
            size="large"
            clearable
            :prefix-icon="User"
            maxlength="20"
          />
        </el-form-item>

        <el-form-item>
          <el-button
            type="primary"
            size="large"
            :loading="loading"
            @click="handleJoinRoom"
            class="join-btn"
          >
            {{ step === 'identity' ? '确认身份' : '进入房间' }}
          </el-button>
        </el-form-item>
      </el-form>

      <!-- Step 2: Select identity -->
      <div v-if="step === 'identity' && members.length > 0" class="identity-section">
        <el-divider content-position="center">选择身份</el-divider>
        <el-table
          :data="members"
          style="width: 100%"
          highlight-current-row
          @row-click="handleSelectMember"
        >
          <el-table-column prop="displayName" label="成员名称" />
          <el-table-column prop="joinOrder" label="序号" width="60" align="center" />
          <el-table-column prop="hasPassword" label="密码保护" width="90" align="center">
            <template #default="{ row }">
              <el-tag :type="row.hasPassword ? 'warning' : 'success'" size="small">
                {{ row.hasPassword ? '需要密码' : '无需密码' }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column width="80" align="center">
            <template #default>
              <el-button size="small" type="primary" text>选择</el-button>
            </template>
          </el-table-column>
        </el-table>
        <el-alert
          title="提示：请点击表格中的成员行来选择你的身份"
          type="info"
          :closable="false"
          show-icon
          class="identity-alert"
        />
      </div>
    </el-card>

    <!-- Identity password dialog -->
    <el-dialog
      v-model="identityDialogVisible"
      title="身份验证"
      width="400px"
      :close-on-click-modal="false"
    >
      <el-form :model="identityForm" @submit.prevent="handleConfirmIdentity">
        <el-form-item label="请输入该成员的保护密码">
          <el-input
            v-model="identityForm.password"
            type="password"
            show-password
            placeholder="输入密码"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="identityDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="identityLoading" @click="handleConfirmIdentity">
          确认
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormRules } from 'element-plus'
import { HomeFilled, Key, Lock, User } from '@element-plus/icons-vue'
import { joinRoom, selectIdentity } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import type { MemberInfo, JoinRoomResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(false)
const identityLoading = ref(false)
const step = ref<'code' | 'identity'>('code')
const showPassword = ref(false)
const showNameInput = ref(false)
const members = ref<MemberInfo[]>([])
const selectedMember = ref<MemberInfo | null>(null)
const identityDialogVisible = ref(false)
const identityForm = reactive({ password: '' })
const joinResponse = ref<JoinRoomResponse | null>(null)

const formRef = ref<FormInstance>()
const form = reactive({
  roomCode: '',
  password: '',
  displayName: ''
})

const rules: FormRules = {
  roomCode: [
    { required: true, message: '请输入房间号', trigger: 'blur' },
    { min: 2, max: 20, message: '房间号长度为 2-20 个字符', trigger: 'blur' }
  ]
}

onMounted(() => {
  const savedCode = localStorage.getItem('cleaning_last_room_code')
  if (savedCode) {
    form.roomCode = savedCode
  }
})

async function handleJoinRoom() {
  if (!formRef.value) return
  await formRef.value.validate(async (valid) => {
    if (!valid) return
    loading.value = true
    try {
      const res = await joinRoom({
        roomCode: form.roomCode,
        password: form.password || undefined,
        displayName: form.displayName || undefined
      })
      localStorage.setItem('cleaning_last_room_code', form.roomCode)

      const data = res.data

      // If room is BUILDING and user is creator, go to setup
      if (data.status === 'BUILDING' && data.isCreator) {
        roomStore.setAuth(data.roomCode, data.userToken, data.memberId, data.displayName, data.role)
        router.push('/pc/setup')
        return
      }

      // If members list is provided, show identity selection
      if (data.members && data.members.length > 0) {
        joinResponse.value = data
        members.value = data.members
        step.value = 'identity'
        ElMessage.info('请选择你的成员身份')
        return
      }

      // Auto-identified or no members needed
      if (data.memberId) {
        roomStore.setAuth(data.roomCode, data.userToken, data.memberId, data.displayName, data.role)
        if (data.status === 'BUILDING') {
          router.push('/pc/setup')
        } else {
          router.push('/pc/dashboard')
        }
      } else {
        showNameInput.value = true
        ElMessage.info('请输入你的显示名称')
      }
    } catch (err: any) {
      ElMessage.error(err.message || '加入房间失败')
      // Show password field on auth error
      if (err.message?.includes('密码')) {
        showPassword.value = true
      }
    } finally {
      loading.value = false
    }
  })
}

function handleSelectMember(row: MemberInfo) {
  selectedMember.value = row
  if (row.hasPassword) {
    identityDialogVisible.value = true
    identityForm.password = ''
  } else {
    confirmSelectIdentity()
  }
}

async function handleConfirmIdentity() {
  if (!selectedMember.value || !joinResponse.value) return
  identityLoading.value = true
  try {
    const res = await selectIdentity({
      roomCode: joinResponse.value.roomCode,
      memberId: selectedMember.value.memberId,
      password: identityForm.password || undefined,
      userToken: joinResponse.value.userToken
    })
    const data = res.data
    roomStore.setAuth(data.roomCode, data.userToken, data.memberId, data.displayName, data.role)
    identityDialogVisible.value = false
    ElMessage.success('身份确认成功')
    if (data.status === 'BUILDING') {
      router.push('/pc/setup')
    } else {
      router.push('/pc/dashboard')
    }
  } catch (err: any) {
    ElMessage.error(err.message || '身份验证失败')
  } finally {
    identityLoading.value = false
  }
}

async function confirmSelectIdentity() {
  if (!selectedMember.value || !joinResponse.value) return
  try {
    const res = await selectIdentity({
      roomCode: joinResponse.value.roomCode,
      memberId: selectedMember.value.memberId,
      userToken: joinResponse.value.userToken
    })
    const data = res.data
    roomStore.setAuth(data.roomCode, data.userToken, data.memberId, data.displayName, data.role)
    ElMessage.success('身份确认成功')
    if (data.status === 'BUILDING') {
      router.push('/pc/setup')
    } else {
      router.push('/pc/dashboard')
    }
  } catch (err: any) {
    ElMessage.error(err.message || '身份验证失败')
  }
}
</script>

<style scoped>
.join-room-page {
  display: flex;
  justify-content: center;
  align-items: center;
  min-height: 100vh;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  padding: 20px;
}

.join-card {
  width: 100%;
  max-width: 500px;
  border-radius: 12px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 10px;
}

.card-title {
  font-size: 20px;
  font-weight: 600;
  color: #303133;
}

.join-btn {
  width: 100%;
}

.identity-section {
  margin-top: 16px;
}

.identity-alert {
  margin-top: 12px;
}
</style>
