<template>
  <div class="requests-page">
    <van-nav-bar
      title="申请管理"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <van-tabs v-model:active="activeTab" sticky>
      <van-tab title="待处理">
        <van-pull-refresh v-model="refreshingPending" @refresh="loadPendingRequests">
          <template v-if="pendingRequests.length > 0">
            <van-cell-group inset v-for="req in pendingRequests" :key="req.id" style="margin-bottom: 8px">
              <van-cell>
                <template #title>
                  <div class="request-header">
                    <van-tag :type="requestTypeTag(req.requestType)" size="small">
                      {{ requestTypeLabel(req.requestType) }}
                    </van-tag>
                    <span class="request-requester">{{ req.requesterName }}</span>
                  </div>
                </template>
                <template #label>
                  <div class="request-body">
                    <div v-if="req.reason" class="request-reason">原因: {{ req.reason }}</div>
                    <div v-if="req.targetDate" class="request-detail">目标日期: {{ req.targetDate }}</div>
                    <div v-if="req.targetMemberName" class="request-detail">换班人: {{ req.targetMemberName }}</div>
                    <div v-if="req.originalScheduleDate" class="request-detail">原排期: {{ req.originalScheduleDate }}</div>
                    <div class="request-time">提交于: {{ formatTime(req.createdAt) }}</div>
                    <div class="request-votes" v-if="req.votes.length > 0">
                      {{ req.votes.filter(v => v.vote).length }}/{{ req.votes.length }} 已投票
                    </div>
                  </div>
                </template>
              </van-cell>
              <div class="vote-buttons">
                <van-button size="small" type="success" @click="handleVote(req.id, 'APPROVE')">同意</van-button>
                <van-button size="small" type="danger" @click="handleVote(req.id, 'REJECT')">拒绝</van-button>
              </div>
            </van-cell-group>
          </template>
          <van-empty v-else description="暂无待处理的申请" />
        </van-pull-refresh>
      </van-tab>

      <van-tab title="我的申请">
        <van-pull-refresh v-model="refreshingMine" @refresh="loadMyRequests">
          <template v-if="myRequests.length > 0">
            <van-cell-group inset v-for="req in myRequests" :key="req.id" style="margin-bottom: 8px">
              <van-cell>
                <template #title>
                  <div class="request-header">
                    <van-tag :type="requestTypeTag(req.requestType)" size="small">
                      {{ requestTypeLabel(req.requestType) }}
                    </van-tag>
                    <van-tag
                      :type="req.status === 'APPROVED' ? 'success' : req.status === 'REJECTED' ? 'danger' : req.status === 'PENDING' ? 'warning' : ''"
                      size="small"
                    >
                      {{ statusLabel(req.status) }}
                    </van-tag>
                  </div>
                </template>
                <template #label>
                  <div class="request-body">
                    <div v-if="req.reason">原因: {{ req.reason }}</div>
                    <div v-if="req.targetDate">目标日期: {{ req.targetDate }}</div>
                    <div class="request-time">{{ formatTime(req.createdAt) }}</div>
                    <div class="request-votes" v-if="req.votes.length > 0">
                      {{ req.votes.filter(v => v.vote === 'APPROVE').length }}/{{ req.votes.length }} 已投票
                    </div>
                  </div>
                </template>
              </van-cell>
            </van-cell-group>
          </template>
          <van-empty v-else description="暂无申请记录" />
        </van-pull-refresh>
      </van-tab>

      <van-tab title="新建申请">
        <van-form @submit="handleCreateRequest">
          <van-cell-group inset title="申请类型">
            <van-field
              v-model="newRequestType"
              label="类型"
              readonly
              is-link
              placeholder="请选择申请类型"
              @click="showTypePicker = true"
            />
          </van-cell-group>

          <van-cell-group inset title="申请详情" v-if="newRequestType">
            <van-field
              v-if="needsTargetDate"
              v-model="newRequest.targetDate"
              label="目标日期"
              readonly
              is-link
              placeholder="请选择日期"
              @click="showDatePicker = true"
              :rules="[{ required: true, message: '请选择日期' }]"
            />
            <van-field
              v-if="newRequestType === 'SWAP'"
              v-model="newRequest.targetMemberId"
              label="换班对象"
              readonly
              is-link
              placeholder="请选择换班对象"
              :rules="[{ required: true, message: '请选择换班对象' }]"
              @click="showMemberPicker = true"
            />
            <van-field
              v-model="newRequest.reason"
              label="原因"
              type="textarea"
              rows="3"
              placeholder="请输入申请原因"
              :rules="[{ required: true, message: '请输入原因' }]"
            />
          </van-cell-group>

          <div class="submit-wrapper" v-if="newRequestType">
            <van-button
              round
              block
              type="primary"
              native-type="submit"
              :loading="creating"
            >
              提交申请
            </van-button>
          </div>
        </van-form>
      </van-tab>
    </van-tabs>

    <van-popup v-model:show="showTypePicker" position="bottom" round>
      <van-picker
        :columns="requestTypeOptions"
        @confirm="handleTypeConfirm"
        @cancel="showTypePicker = false"
      />
    </van-popup>

    <van-popup v-model:show="showDatePicker" position="bottom" round>
      <van-datetime-picker
        v-model="datePickerValue"
        type="date"
        title="选择日期"
        :min-date="minDate"
        @confirm="handleDateConfirm"
        @cancel="showDatePicker = false"
      />
    </van-popup>

    <van-popup v-model:show="showMemberPicker" position="bottom" round>
      <van-picker
        :columns="memberOptions"
        @confirm="handleMemberConfirm"
        @cancel="showMemberPicker = false"
      />
    </van-popup>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { showToast } from 'vant'
import { createRequest, getPendingRequests, getMyRequests, voteRequest } from '@/api/scheduleRequest'
import { useRoomStore } from '@/stores/room'
import type { ScheduleRequestResponse } from '@/types/api'

const route = useRoute()
const roomStore = useRoomStore()

const activeTab = ref(0)
const refreshingPending = ref(false)
const refreshingMine = ref(false)
const creating = ref(false)

const pendingRequests = ref<ScheduleRequestResponse[]>([])
const myRequests = ref<ScheduleRequestResponse[]>([])

const showTypePicker = ref(false)
const showDatePicker = ref(false)
const showMemberPicker = ref(false)
const newRequestType = ref('')
const datePickerValue = ref([new Date().getFullYear().toString(), (new Date().getMonth() + 1).toString(), new Date().getDate().toString()])
const minDate = new Date()

const newRequest = reactive({
  targetDate: '',
  targetMemberId: '',
  reason: '',
})

const requestTypeOptions = [
  { text: '请假', value: 'LEAVE' },
  { text: '延期', value: 'DEFER' },
  { text: '换班', value: 'SWAP' },
  { text: '提前打扫', value: 'ADVANCE' },
]

const needsTargetDate = computed(() =>
  ['DEFER', 'ADVANCE', 'SWAP'].includes(newRequestType.value)
)

const memberOptions = computed(() => {
  return [{ text: roomStore.displayName, value: roomStore.memberId?.toString() || '' }]
})

onMounted(() => {
  const tabParam = route.query.tab
  if (tabParam === 'new') activeTab.value = 2
  else if (tabParam === 'mine') activeTab.value = 1
  else activeTab.value = 0

  const typeParam = route.query.type
  if (typeParam && typeof typeParam === 'string') {
    const upperType = typeParam.toUpperCase()
    if (['LEAVE', 'DEFER', 'SWAP', 'ADVANCE'].includes(upperType)) {
      newRequestType.value = upperType
    }
  }

  loadPendingRequests()
  loadMyRequests()
})

async function loadPendingRequests() {
  refreshingPending.value = true
  try {
    const res = await getPendingRequests()
    pendingRequests.value = res.data || []
  } catch {
    pendingRequests.value = []
  } finally {
    refreshingPending.value = false
  }
}

async function loadMyRequests() {
  refreshingMine.value = true
  try {
    const res = await getMyRequests()
    myRequests.value = res.data || []
  } catch {
    myRequests.value = []
  } finally {
    refreshingMine.value = false
  }
}

async function handleVote(requestId: number, vote: string) {
  try {
    await voteRequest(requestId, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote,
    })
    showToast(vote === 'APPROVE' ? '已同意' : '已拒绝')
    pendingRequests.value = pendingRequests.value.filter(r => r.id !== requestId)
  } catch {
    // error handled by interceptor
  }
}

async function handleCreateRequest() {
  if (!newRequestType.value) return

  creating.value = true
  try {
    const data: any = {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      requestType: newRequestType.value,
      reason: newRequest.reason,
    }

    if (newRequest.targetDate) {
      data.targetDate = newRequest.targetDate
    }
    if (newRequest.targetMemberId) {
      data.targetMemberId = Number(newRequest.targetMemberId)
    }

    await createRequest(data)
    showToast('申请已提交')

    newRequestType.value = ''
    newRequest.targetDate = ''
    newRequest.targetMemberId = ''
    newRequest.reason = ''

    activeTab.value = 1
    loadMyRequests()
  } catch {
    // error handled by interceptor
  } finally {
    creating.value = false
  }
}

function handleTypeConfirm({ selectedOptions }: { selectedOptions: { value: string }[] }) {
  newRequestType.value = selectedOptions[0].value
  showTypePicker.value = false
  newRequest.targetDate = ''
  newRequest.targetMemberId = ''
  newRequest.reason = ''
}

function handleDateConfirm({ selectedValues }: { selectedValues: string[] }) {
  newRequest.targetDate = `${selectedValues[0]}-${selectedValues[1].padStart(2, '0')}-${selectedValues[2].padStart(2, '0')}`
  showDatePicker.value = false
}

function handleMemberConfirm({ selectedOptions }: { selectedOptions: { value: string; text: string }[] }) {
  newRequest.targetMemberId = selectedOptions[0].text
  showMemberPicker.value = false
}

function requestTypeLabel(type: string): string {
  const map: Record<string, string> = {
    LEAVE: '请假', DEFER: '延期', SWAP: '换班', ADVANCE: '提前打扫'
  }
  return map[type] || type
}

function requestTypeTag(type: string): 'primary' | 'warning' | 'danger' | '' {
  if (type === 'LEAVE') return 'danger'
  if (type === 'DEFER') return 'warning'
  if (type === 'SWAP') return 'primary'
  if (type === 'ADVANCE') return 'success'
  return ''
}

function statusLabel(status: string): string {
  const map: Record<string, string> = {
    PENDING: '投票中', APPROVED: '已通过', REJECTED: '已拒绝', CANCELLED: '已取消'
  }
  return map[status] || status
}

function formatTime(dateStr: string): string {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  const hour = String(date.getHours()).padStart(2, '0')
  const min = String(date.getMinutes()).padStart(2, '0')
  return `${month}-${day} ${hour}:${min}`
}
</script>

<style scoped>
.requests-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.request-header {
  display: flex;
  align-items: center;
  gap: 8px;
}

.request-requester {
  font-weight: 500;
}

.request-body {
  margin-top: 4px;
  font-size: 13px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.request-reason {
  color: var(--van-gray-7);
}

.request-detail {
  color: var(--van-gray-6);
}

.request-time {
  color: var(--van-gray-5);
  font-size: 12px;
  margin-top: 2px;
}

.request-votes {
  color: var(--van-primary-color);
  font-size: 12px;
}

.vote-buttons {
  display: flex;
  gap: 8px;
  padding: 8px 16px 12px;
  justify-content: flex-end;
}

.submit-wrapper {
  margin: 24px 16px;
}
</style>
