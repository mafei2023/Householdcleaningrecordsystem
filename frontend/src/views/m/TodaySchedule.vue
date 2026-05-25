<template>
  <div class="today-schedule">
    <van-nav-bar
      :title="navTitle"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <van-pull-refresh v-model="refreshing" @refresh="onRefresh">
      <template v-if="loading">
        <div class="loading-placeholder">
          <van-loading size="24" />
          <span>加载中...</span>
        </div>
      </template>

      <template v-else-if="!schedule">
        <van-empty description="今天没有打扫任务" />
        <div class="empty-action">
          <van-button type="primary" size="small" @click="$router.push('/m/requests?tab=new&type=advance')">
            申请提前打扫
          </van-button>
        </div>
      </template>

      <template v-else>
        <div class="schedule-header">
          <div class="schedule-meta">
            <span>{{ schedule.scheduleDate }}</span>
            <van-tag :type="statusTagType" size="medium">{{ schedule.status }}</van-tag>
            <van-tag v-if="schedule.isBacklog" type="warning" size="medium">积压</van-tag>
          </div>
          <div class="schedule-member">
            负责人: {{ schedule.assignedMember?.displayName || '-' }}
          </div>
        </div>

        <div class="items-section">
          <van-cell-group inset>
            <van-swipe-cell
              v-for="item in schedule.items"
              :key="item.itemId"
              :disabled="!canSubmitItem(item)"
            >
              <van-cell
                :title="item.itemName"
                :title-class="item.status === 'APPROVED' ? 'completed-item' : ''"
              >
                <template #label>
                  <div class="item-tags">
                    <van-tag
                      :type="sourceTagType(item.source)"
                      size="mini"
                      plain
                    >
                      {{ sourceLabel(item.source) }}
                    </van-tag>
                    <van-tag
                      :type="itemStatusTagType(item.status)"
                      size="mini"
                      style="margin-left: 4px"
                    >
                      {{ itemStatusLabel(item.status) }}
                    </van-tag>
                  </div>
                  <div v-if="item.approvedByName" class="approver-info">
                    审核人: {{ item.approvedByName }}
                  </div>
                  <div v-if="item.rejectedReason" class="reject-reason">
                    驳回原因: {{ item.rejectedReason }}
                  </div>
                </template>

                <template #right-icon v-if="isAssignedMember && item.status === 'PENDING'">
                  <van-checkbox
                    v-model="selectedItems[item.itemId]"
                    @click.stop
                  />
                </template>
              </van-cell>

              <template #right v-if="canSubmitItem(item)">
                <van-button
                  square
                  type="primary"
                  text="提交"
                  @click="handleSubmitItem(item.itemId)"
                />
              </template>
            </van-swipe-cell>
          </van-cell-group>
        </div>

        <div class="submit-all-section" v-if="isAssignedMember && pendingItems.length > 0">
          <van-button
            round
            block
            type="primary"
            :loading="submittingAll"
            @click="handleSubmitAll"
          >
            一键提交全部 ({{ selectedCount || pendingItems.length }})
          </van-button>
        </div>

        <div v-if="canAudit && pendingItems.length > 0" class="audit-section">
          <div class="audit-title">审核操作</div>
          <div class="audit-buttons">
            <van-button type="success" size="small" :loading="auditing" @click="handleAuditAll(true)">
              一键审核通过
            </van-button>
            <van-button type="danger" size="small" :loading="auditing" @click="handleAuditAll(false)">
              驳回全部
            </van-button>
          </div>
        </div>

        <div class="bottom-spacer" />
      </template>
    </van-pull-refresh>

    <van-dialog
      v-model:show="showRejectDialog"
      title="驳回原因"
      show-cancel-button
      @confirm="handleRejectConfirm"
    >
      <div class="reject-dialog-body">
        <van-field
          v-model="rejectReason"
          type="textarea"
          placeholder="请输入驳回原因"
          rows="3"
        />
      </div>
    </van-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { showToast } from 'vant'
import { getTodaySchedule, submitItem, submitAll, auditItem, auditAll } from '@/api/schedule'
import { useRoomStore } from '@/stores/room'
import type { TodayScheduleResponse, ScheduleItemResponse } from '@/types/api'

const roomStore = useRoomStore()

const loading = ref(true)
const refreshing = ref(false)
const submittingAll = ref(false)
const auditing = ref(false)
const showRejectDialog = ref(false)
const rejectReason = ref('')
const pendingRejectCallback = ref<(() => void) | null>(null)

const schedule = ref<TodayScheduleResponse | null>(null)
const selectedItems = reactive<Record<number, boolean>>({})

const navTitle = computed(() => {
  if (!schedule.value) return '今日任务'
  return schedule.value.assignedMember?.displayName
    ? `${schedule.value.scheduleDate} - ${schedule.value.assignedMember.displayName}`
    : schedule.value.scheduleDate
})

const isAssignedMember = computed(() => {
  if (!schedule.value) return false
  return schedule.value.assignedMember?.memberId === roomStore.memberId
})

const canAudit = computed(() => {
  if (!schedule.value) return false
  return schedule.value.canAudit && !isAssignedMember.value
})

const pendingItems = computed(() =>
  schedule.value?.items.filter(i => i.status === 'PENDING') ?? []
)

const selectedCount = computed(() =>
  Object.values(selectedItems).filter(Boolean).length
)

const statusTagType = computed(() => {
  const s = schedule.value?.status
  if (s === 'COMPLETED') return 'success'
  if (s === 'PENDING') return 'warning'
  if (s === 'OVERDUE') return 'danger'
  if (s === 'PAUSED') return ''
  return 'primary'
})

onMounted(() => {
  loadSchedule()
})

async function loadSchedule() {
  loading.value = true
  try {
    const res = await getTodaySchedule()
    schedule.value = res.data
  } catch {
    schedule.value = null
  } finally {
    loading.value = false
  }
}

async function onRefresh() {
  await loadSchedule()
  refreshing.value = false
}

function canSubmitItem(item: ScheduleItemResponse): boolean {
  return isAssignedMember.value && item.status === 'PENDING'
}

async function handleSubmitItem(itemId: number) {
  if (!schedule.value) return
  try {
    await submitItem(schedule.value.scheduleId, itemId, roomStore.userToken)
    const item = schedule.value.items.find(i => i.itemId === itemId)
    if (item) item.status = 'SUBMITTED'
    showToast('提交成功')
  } catch {
    // error handled by interceptor
  }
}

async function handleSubmitAll() {
  if (!schedule.value) return

  const itemIds = selectedCount > 0
    ? Object.entries(selectedItems).filter(([, v]) => v).map(([k]) => Number(k))
    : pendingItems.value.map(i => i.itemId)

  submittingAll.value = true
  try {
    if (itemIds.length === schedule.value.items.filter(i => i.status === 'PENDING').length) {
      await submitAll(schedule.value.scheduleId, roomStore.userToken)
      schedule.value.items.forEach(i => {
        if (i.status === 'PENDING') i.status = 'SUBMITTED'
      })
    } else {
      for (const id of itemIds) {
        await submitItem(schedule.value.scheduleId, id, roomStore.userToken)
        const item = schedule.value.items.find(i => i.itemId === id)
        if (item) item.status = 'SUBMITTED'
      }
    }
    Object.keys(selectedItems).forEach(k => delete selectedItems[Number(k)])
    showToast('提交成功')
  } catch {
    // error handled by interceptor
  } finally {
    submittingAll.value = false
  }
}

async function handleAuditAll(approved: boolean) {
  if (!schedule.value) return

  if (!approved) {
    pendingRejectCallback.value = () => performAuditAll(false)
    showRejectDialog.value = true
    return
  }

  await performAuditAll(true)
}

async function performAuditAll(approved: boolean) {
  if (!schedule.value) return
  auditing.value = true
  try {
    await auditAll(schedule.value.scheduleId, {
      userToken: roomStore.userToken,
      approved,
      reason: approved ? undefined : rejectReason.value,
    })

    schedule.value.items.forEach(i => {
      if (i.status === 'SUBMITTED') {
        i.status = approved ? 'APPROVED' : 'REJECTED'
        if (!approved) i.rejectedReason = rejectReason.value
      }
    })
    showToast(approved ? '审核通过' : '已驳回')
  } catch {
    // error handled by interceptor
  } finally {
    auditing.value = false
    rejectReason.value = ''
  }
}

function handleRejectConfirm() {
  pendingRejectCallback.value?.()
  pendingRejectCallback.value = null
  showRejectDialog.value = false
}

function sourceTagType(source: string): string {
  if (source === 'PERMANENT') return 'primary'
  if (source === 'TEMPORARY') return 'warning'
  if (source === 'BACKLOG') return 'danger'
  return ''
}

function sourceLabel(source: string): string {
  if (source === 'PERMANENT') return '固定'
  if (source === 'TEMPORARY') return '临时'
  if (source === 'BACKLOG') return '积压'
  return source
}

function itemStatusTagType(status: string): string {
  if (status === 'APPROVED') return 'success'
  if (status === 'PENDING') return 'warning'
  if (status === 'SUBMITTED') return 'primary'
  if (status === 'REJECTED') return 'danger'
  return ''
}

function itemStatusLabel(status: string): string {
  if (status === 'PENDING') return '待提交'
  if (status === 'SUBMITTED') return '已提交'
  if (status === 'APPROVED') return '已通过'
  if (status === 'REJECTED') return '已驳回'
  return status
}
</script>

<style scoped>
.today-schedule {
  min-height: 100vh;
  background: var(--van-background-2);
}

.loading-placeholder {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 60px 0;
  gap: 12px;
  color: var(--van-gray-5);
  font-size: 14px;
}

.empty-action {
  text-align: center;
  margin-top: -20px;
}

.schedule-header {
  padding: 16px;
  background: #fff;
  margin-bottom: 12px;
}

.schedule-meta {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 15px;
  font-weight: 600;
  margin-bottom: 6px;
}

.schedule-member {
  font-size: 13px;
  color: var(--van-gray-6);
}

.items-section {
  margin-bottom: 16px;
}

.item-tags {
  display: flex;
  align-items: center;
}

.completed-item {
  text-decoration: line-through;
  color: var(--van-gray-5);
}

.approver-info {
  font-size: 12px;
  color: var(--van-green);
  margin-top: 2px;
}

.reject-reason {
  font-size: 12px;
  color: var(--van-red);
  margin-top: 2px;
}

.submit-all-section {
  padding: 0 16px;
  margin-bottom: 16px;
}

.audit-section {
  margin: 0 16px 16px;
  background: #fff;
  border-radius: 8px;
  padding: 16px;
}

.audit-title {
  font-size: 14px;
  font-weight: 600;
  margin-bottom: 10px;
}

.audit-buttons {
  display: flex;
  gap: 12px;
}

.reject-dialog-body {
  padding: 12px 16px;
}

.bottom-spacer {
  height: 40px;
}

:deep(.van-swipe-cell__right) {
  display: flex;
  align-items: stretch;
}

:deep(.van-swipe-cell__right .van-button) {
  height: 100%;
  padding: 0 16px;
}
</style>
