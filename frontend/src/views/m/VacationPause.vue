<template>
  <div class="vacation-pause-page">
    <van-nav-bar
      title="节假日暂停"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <van-tabs v-model:active="activeTab" sticky>
      <van-tab title="进行中">
        <van-pull-refresh v-model="refreshingActive" @refresh="loadActivePauses">
          <template v-if="activePauses.length > 0">
            <van-cell-group inset v-for="pause in activePauses" :key="pause.id" style="margin-bottom: 8px">
              <van-cell>
                <template #title>
                  <div class="pause-header">
                    <van-tag type="success" size="small">进行中</van-tag>
                    <span>{{ pause.startDate }} ~ {{ pause.endDate }}</span>
                  </div>
                </template>
                <template #label>
                  <div class="pause-body">
                    <span>提议人: {{ pause.requesterName }}</span>
                    <span class="pause-created">创建于: {{ formatTime(pause.createdAt) }}</span>
                  </div>
                </template>
              </van-cell>
            </van-cell-group>
          </template>
          <van-empty v-else description="暂无进行中的暂停" />
        </van-pull-refresh>
      </van-tab>

      <van-tab title="待投票">
        <van-pull-refresh v-model="refreshingPending" @refresh="loadPendingPauses">
          <template v-if="pendingPauses.length > 0">
            <van-cell-group inset v-for="pause in pendingPauses" :key="pause.id" style="margin-bottom: 8px">
              <van-cell>
                <template #title>
                  <div class="pause-header">
                    <van-tag type="warning" size="small">待投票</van-tag>
                    <span>{{ pause.startDate }} ~ {{ pause.endDate }}</span>
                  </div>
                </template>
                <template #label>
                  <div class="pause-body">
                    <span>提议人: {{ pause.requesterName }}</span>
                    <div class="pause-votes" v-if="pause.votes.length > 0">
                      {{ pause.votes.filter(v => v.vote === 'APPROVE').length }}/{{ pause.votes.length }} 已投票
                    </div>
                  </div>
                </template>
              </van-cell>
              <div class="vote-buttons">
                <van-button size="small" type="success" @click="handleVote(pause.id, 'APPROVE')">同意</van-button>
                <van-button size="small" type="danger" @click="handleVote(pause.id, 'REJECT')">拒绝</van-button>
              </div>
            </van-cell-group>
          </template>
          <van-empty v-else description="暂无待投票的暂停" />
        </van-pull-refresh>
      </van-tab>

      <van-tab title="新建暂停">
        <van-form @submit="handleCreatePause">
          <van-cell-group inset title="暂停日期">
            <van-field
              v-model="newPause.startDate"
              label="开始日期"
              readonly
              is-link
              placeholder="请选择开始日期"
              :rules="[{ required: true, message: '请选择开始日期' }]"
              @click="showStartDatePicker = true"
            />
            <van-field
              v-model="newPause.endDate"
              label="结束日期"
              readonly
              is-link
              placeholder="请选择结束日期"
              :rules="[{ required: true, message: '请选择结束日期' }]"
              @click="showEndDatePicker = true"
            />
          </van-cell-group>

          <div class="submit-wrapper">
            <van-button
              round
              block
              type="primary"
              native-type="submit"
              :loading="creating"
            >
              提交暂停申请
            </van-button>
          </div>
        </van-form>
      </van-tab>

      <van-tab title="历史记录">
        <van-pull-refresh v-model="refreshingHistory" @refresh="loadAllPauses">
          <template v-if="allPauses.length > 0">
            <van-cell-group inset v-for="pause in allPauses" :key="pause.id" style="margin-bottom: 8px">
              <van-cell>
                <template #title>
                  <div class="pause-header">
                    <van-tag
                      :type="pause.status === 'ACTIVE' ? 'success' : pause.status === 'PENDING' ? 'warning' : pause.status === 'REJECTED' ? 'danger' : ''"
                      size="small"
                    >
                      {{ pauseStatusLabel(pause.status) }}
                    </van-tag>
                    <span>{{ pause.startDate }} ~ {{ pause.endDate }}</span>
                  </div>
                </template>
                <template #label>
                  <div class="pause-body">
                    <span>提议人: {{ pause.requesterName }}</span>
                    <span class="pause-created">创建于: {{ formatTime(pause.createdAt) }}</span>
                  </div>
                </template>
              </van-cell>
            </van-cell-group>
          </template>
          <van-empty v-else description="暂无暂停记录" />
        </van-pull-refresh>
      </van-tab>
    </van-tabs>

    <van-popup v-model:show="showStartDatePicker" position="bottom" round>
      <van-datetime-picker
        v-model="startDatePickerValue"
        type="date"
        title="选择开始日期"
        :min-date="minDate"
        @confirm="handleStartDateConfirm"
        @cancel="showStartDatePicker = false"
      />
    </van-popup>

    <van-popup v-model:show="showEndDatePicker" position="bottom" round>
      <van-datetime-picker
        v-model="endDatePickerValue"
        type="date"
        title="选择结束日期"
        :min-date="minEndDate"
        @confirm="handleEndDateConfirm"
        @cancel="showEndDatePicker = false"
      />
    </van-popup>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { showToast } from 'vant'
import { createPause, getActivePauses, getAllPauses, votePause } from '@/api/vacationPause'
import { useRoomStore } from '@/stores/room'
import type { VacationPauseResponse } from '@/types/api'

const roomStore = useRoomStore()

const activeTab = ref(0)
const refreshingActive = ref(false)
const refreshingPending = ref(false)
const refreshingHistory = ref(false)
const creating = ref(false)

const activePauses = ref<VacationPauseResponse[]>([])
const pendingPauses = ref<VacationPauseResponse[]>([])
const allPauses = ref<VacationPauseResponse[]>([])

const showStartDatePicker = ref(false)
const showEndDatePicker = ref(false)

const today = new Date()
const minDate = new Date(today.getFullYear(), today.getMonth(), today.getDate())
const minEndDate = ref(minDate)

const startDatePickerValue = ref([
  today.getFullYear().toString(),
  (today.getMonth() + 1).toString(),
  today.getDate().toString(),
])
const endDatePickerValue = ref([
  today.getFullYear().toString(),
  (today.getMonth() + 1).toString(),
  today.getDate().toString(),
])

const newPause = reactive({
  startDate: '',
  endDate: '',
})

onMounted(() => {
  loadActivePauses()
  loadPendingPauses()
})

async function loadActivePauses() {
  refreshingActive.value = true
  try {
    const res = await getActivePauses()
    activePauses.value = res.data || []
  } catch {
    activePauses.value = []
  } finally {
    refreshingActive.value = false
  }
}

async function loadPendingPauses() {
  refreshingPending.value = true
  try {
    const res = await getAllPauses()
    pendingPauses.value = (res.data || []).filter(p => p.status === 'PENDING')
  } catch {
    pendingPauses.value = []
  } finally {
    refreshingPending.value = false
  }
}

async function loadAllPauses() {
  refreshingHistory.value = true
  try {
    const res = await getAllPauses()
    allPauses.value = res.data || []
  } catch {
    allPauses.value = []
  } finally {
    refreshingHistory.value = false
  }
}

async function handleVote(pauseId: number, vote: string) {
  try {
    await votePause(pauseId, {
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      vote,
    })
    showToast(vote === 'APPROVE' ? '已同意' : '已拒绝')
    await loadPendingPauses()
    await loadActivePauses()
  } catch {
    // error handled by interceptor
  }
}

async function handleCreatePause() {
  if (!newPause.startDate || !newPause.endDate) return

  if (newPause.endDate < newPause.startDate) {
    showToast('结束日期不能早于开始日期')
    return
  }

  creating.value = true
  try {
    await createPause({
      roomCode: roomStore.roomCode,
      userToken: roomStore.userToken,
      startDate: newPause.startDate,
      endDate: newPause.endDate,
    })
    showToast('暂停申请已提交')
    newPause.startDate = ''
    newPause.endDate = ''
    await loadPendingPauses()
  } catch {
    // error handled by interceptor
  } finally {
    creating.value = false
  }
}

function handleStartDateConfirm({ selectedValues }: { selectedValues: string[] }) {
  const date = `${selectedValues[0]}-${selectedValues[1].padStart(2, '0')}-${selectedValues[2].padStart(2, '0')}`
  newPause.startDate = date
  showStartDatePicker.value = false

  const parts = selectedValues.map(Number)
  minEndDate.value = new Date(parts[0], parts[1] - 1, parts[2])
}

function handleEndDateConfirm({ selectedValues }: { selectedValues: string[] }) {
  const date = `${selectedValues[0]}-${selectedValues[1].padStart(2, '0')}-${selectedValues[2].padStart(2, '0')}`
  newPause.endDate = date
  showEndDatePicker.value = false
}

function pauseStatusLabel(status: string): string {
  const map: Record<string, string> = {
    ACTIVE: '进行中', PENDING: '投票中', APPROVED: '已通过', REJECTED: '已拒绝', EXPIRED: '已过期'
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
.vacation-pause-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.pause-header {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
}

.pause-body {
  margin-top: 4px;
  font-size: 13px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.pause-created {
  color: var(--van-gray-5);
  font-size: 12px;
}

.pause-votes {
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
