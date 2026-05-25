<template>
  <div class="schedule-page" v-loading="loading">
    <!-- Page header -->
    <div class="page-header">
      <div class="header-left">
        <h2 class="page-title">
          <el-icon :size="22"><List /></el-icon>
          任务管理
        </h2>
        <div class="header-meta" v-if="todaySchedule">
          <el-tag size="default">{{ todaySchedule.scheduleDate }}</el-tag>
          <span class="meta-sep">|</span>
          <span>负责人：<strong>{{ todaySchedule.assignedMember.displayName }}</strong></span>
          <el-tag
            :type="scheduleStatusTag"
            size="default"
            style="margin-left: 8px;"
          >
            {{ scheduleStatusText }}
          </el-tag>
        </div>
      </div>
      <div class="header-actions" v-if="todaySchedule">
        <el-button
          v-if="isAssignee && hasPendingItems"
          type="primary"
          @click="handleSubmitAll"
          :loading="submittingAll"
        >
          <el-icon><Check /></el-icon>
          一键提交全部
        </el-button>
        <el-button
          v-if="todaySchedule.canAudit && hasSubmittedItems"
          type="success"
          @click="handleBatchAudit(true)"
          :loading="auditingAll"
        >
          <el-icon><Select /></el-icon>
          全部通过
        </el-button>
        <el-button
          v-if="todaySchedule.canAudit && hasSubmittedItems"
          type="danger"
          @click="showRejectAllDialog = true"
        >
          <el-icon><Close /></el-icon>
          全部驳回
        </el-button>
      </div>
    </div>

    <!-- Schedule metadata -->
    <el-descriptions :column="4" border size="small" class="schedule-meta" v-if="todaySchedule">
      <el-descriptions-item label="日期">{{ todaySchedule.scheduleDate }}</el-descriptions-item>
      <el-descriptions-item label="周期">{{ todaySchedule.period }}</el-descriptions-item>
      <el-descriptions-item label="负责人">{{ todaySchedule.assignedMember.displayName }}</el-descriptions-item>
      <el-descriptions-item label="状态">
        <el-tag :type="scheduleStatusTag" size="small">{{ scheduleStatusText }}</el-tag>
        <el-tag v-if="todaySchedule.isBacklog" type="danger" size="small" style="margin-left: 4px;">补欠</el-tag>
      </el-descriptions-item>
    </el-descriptions>

    <!-- Items table -->
    <el-card shadow="hover" class="schedule-card" v-if="todaySchedule">
      <template #header>
        <div class="card-header">
          <el-icon><Tickets /></el-icon>
          <span>任务清单</span>
          <span class="task-count">
            {{ completedCount }}/{{ todaySchedule.items.length }} 已完成
          </span>
        </div>
      </template>

      <el-table
        ref="tableRef"
        :data="todaySchedule.items"
        style="width: 100%"
        :row-class-name="tableRowClassName"
        @selection-change="handleSelectionChange"
        v-if="todaySchedule.items.length > 0"
      >
        <el-table-column type="selection" width="50" v-if="showBatchSelect" />
        <el-table-column prop="itemName" label="项目名称" min-width="150" />
        <el-table-column label="来源" width="80" align="center">
          <template #default="{ row }">
            <el-tag :type="row.source === 'TEMPLATE' ? 'primary' : 'success'" size="small">
              {{ row.source === 'TEMPLATE' ? '模板' : '追加' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="itemStatusTag(row.status)" size="small">
              {{ itemStatusText(row.status) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="submittedAt" label="提交时间" width="170" align="center">
          <template #default="{ row }">
            {{ row.submittedAt ? formatDateTime(row.submittedAt) : '-' }}
          </template>
        </el-table-column>
        <el-table-column prop="approvedByName" label="审核人" width="100" align="center">
          <template #default="{ row }">
            {{ row.approvedByName || '-' }}
          </template>
        </el-table-column>
        <el-table-column prop="rejectedReason" label="驳回原因" min-width="140">
          <template #default="{ row }">
            <span v-if="row.rejectedReason" class="reject-reason">{{ row.rejectedReason }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="200" align="center" fixed="right">
          <template #default="{ row }">
            <el-button
              v-if="row.status === 'PENDING' && isAssignee"
              type="primary"
              size="small"
              @click="handleSubmitItem(row)"
              :loading="submittingItems.has(row.itemId)"
            >
              提交
            </el-button>
            <template v-if="row.status === 'SUBMITTED' && todaySchedule.canAudit">
              <el-button
                type="success"
                size="small"
                @click="handleAuditItem(row, true)"
                :loading="auditingItems.has(row.itemId)"
              >
                通过
              </el-button>
              <el-button
                type="danger"
                size="small"
                @click="openRejectDialog(row)"
              >
                驳回
              </el-button>
            </template>
            <span v-if="row.status === 'COMPLETED'" class="completed-text">
              <el-icon color="#67C23A"><CircleCheck /></el-icon>
            </span>
            <span v-if="row.status === 'REJECTED'" class="rejected-text">
              已驳回
            </span>
          </template>
        </el-table-column>
      </el-table>

      <el-empty v-else description="任务清单为空" :image-size="80" />
    </el-card>

    <!-- Empty state: no schedule today -->
    <el-empty v-if="!loading && !todaySchedule" description="今天没有打扫任务" :image-size="120" />

    <!-- Reject dialog for single item -->
    <el-dialog v-model="rejectDialogVisible" title="驳回理由" width="450px">
      <el-form @submit.prevent="confirmReject">
        <el-form-item label="请填写驳回原因">
          <el-input
            v-model="rejectReason"
            type="textarea"
            :rows="3"
            placeholder="请输入驳回原因"
            maxlength="200"
            show-word-limit
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="rejectDialogVisible = false">取消</el-button>
        <el-button type="danger" @click="confirmReject" :loading="rejectLoading">确认驳回</el-button>
      </template>
    </el-dialog>

    <!-- Reject all dialog -->
    <el-dialog v-model="showRejectAllDialog" title="驳回全部任务" width="450px">
      <el-form>
        <el-form-item label="请填写驳回原因">
          <el-input
            v-model="rejectAllReason"
            type="textarea"
            :rows="3"
            placeholder="请输入驳回原因"
            maxlength="200"
            show-word-limit
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showRejectAllDialog = false">取消</el-button>
        <el-button type="danger" @click="handleBatchAudit(false)" :loading="auditingAll">确认全部驳回</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import {
  List, Check, Select, Close, Tickets, CircleCheck
} from '@element-plus/icons-vue'
import { getTodaySchedule, submitItem, submitAll, auditItem } from '@/api/schedule'
import { useRoomStore } from '@/stores/room'
import type { TodayScheduleResponse, ScheduleItemResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(true)
const todaySchedule = ref<TodayScheduleResponse | null>(null)
const selectedItems = ref<ScheduleItemResponse[]>([])

// Submit state
const submittingAll = ref(false)
const submittingItems = reactive(new Set<number>())

// Audit state
const auditingAll = ref(false)
const auditingItems = reactive(new Set<number>())
const rejectDialogVisible = ref(false)
const showRejectAllDialog = ref(false)
const rejectReason = ref('')
const rejectAllReason = ref('')
const rejectLoading = ref(false)
const rejectTargetItem = ref<ScheduleItemResponse | null>(null)

const isAssignee = computed(() => {
  if (!todaySchedule.value) return false
  return todaySchedule.value.assignedMember.memberId === roomStore.memberId
})

const hasPendingItems = computed(() => {
  if (!todaySchedule.value) return false
  return todaySchedule.value.items.some(i => i.status === 'PENDING')
})

const hasSubmittedItems = computed(() => {
  if (!todaySchedule.value) return false
  return todaySchedule.value.items.some(i => i.status === 'SUBMITTED')
})

const completedCount = computed(() => {
  if (!todaySchedule.value) return 0
  return todaySchedule.value.items.filter(i => i.status === 'COMPLETED').length
})

const showBatchSelect = computed(() => {
  return isAssignee.value || (todaySchedule.value?.canAudit ?? false)
})

const scheduleStatusText = computed(() => {
  if (!todaySchedule.value) return ''
  const map: Record<string, string> = {
    PENDING: '待打扫', SUBMITTED: '已提交', COMPLETED: '已完成',
    OVERDUE: '已逾期', IN_AUDIT: '审核中'
  }
  return map[todaySchedule.value.status] || todaySchedule.value.status
})

const scheduleStatusTag = computed(() => {
  if (!todaySchedule.value) return 'info'
  const map: Record<string, string> = {
    PENDING: 'warning', SUBMITTED: 'primary', COMPLETED: 'success',
    OVERDUE: 'danger', IN_AUDIT: 'info'
  }
  return map[todaySchedule.value.status] || 'info'
})

function itemStatusTag(status: string) {
  const map: Record<string, string> = {
    PENDING: 'info', SUBMITTED: 'warning', COMPLETED: 'success',
    REJECTED: 'danger'
  }
  return map[status] || 'info'
}

function itemStatusText(status: string) {
  const map: Record<string, string> = {
    PENDING: '待提交', SUBMITTED: '待审核', COMPLETED: '已完成',
    REJECTED: '已驳回'
  }
  return map[status] || status
}

function tableRowClassName({ row }: { row: ScheduleItemResponse }) {
  if (!todaySchedule.value?.isBacklog) return ''
  return 'backlog-row'
}

function handleSelectionChange(rows: ScheduleItemResponse[]) {
  selectedItems.value = rows
}

function formatDateTime(dateStr: string) {
  if (!dateStr) return ''
  const d = new Date(dateStr)
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')} ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
}

async function handleSubmitItem(row: ScheduleItemResponse) {
  if (!todaySchedule.value) return
  submittingItems.add(row.itemId)
  try {
    await submitItem(todaySchedule.value.scheduleId, row.itemId, roomStore.userToken)
    ElMessage.success('提交成功')
    row.status = 'SUBMITTED'
  } catch (err: any) {
    ElMessage.error(err.message || '提交失败')
  } finally {
    submittingItems.delete(row.itemId)
  }
}

async function handleSubmitAll() {
  if (!todaySchedule.value) return
  submittingAll.value = true
  try {
    await submitAll(todaySchedule.value.scheduleId, roomStore.userToken)
    ElMessage.success('全部提交成功')
    await loadData()
  } catch (err: any) {
    ElMessage.error(err.message || '提交失败')
  } finally {
    submittingAll.value = false
  }
}

async function handleAuditItem(row: ScheduleItemResponse, approved: boolean) {
  if (!todaySchedule.value) return
  auditingItems.add(row.itemId)
  try {
    await auditItem(row.itemId, {
      approved,
      userToken: roomStore.userToken,
      reason: approved ? undefined : undefined
    })
    ElMessage.success(approved ? '已通过' : '已驳回')
    row.status = approved ? 'COMPLETED' : 'REJECTED'
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  } finally {
    auditingItems.delete(row.itemId)
  }
}

function openRejectDialog(row: ScheduleItemResponse) {
  rejectTargetItem.value = row
  rejectReason.value = ''
  rejectDialogVisible.value = true
}

async function confirmReject() {
  if (!rejectTargetItem.value || !todaySchedule.value) return
  rejectLoading.value = true
  try {
    await auditItem(rejectTargetItem.value.itemId, {
      approved: false,
      userToken: roomStore.userToken,
      reason: rejectReason.value
    })
    ElMessage.success('已驳回')
    rejectDialogVisible.value = false
    rejectTargetItem.value.status = 'REJECTED'
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  } finally {
    rejectLoading.value = false
  }
}

async function handleBatchAudit(approved: boolean) {
  if (!todaySchedule.value) return
  auditingAll.value = true
  try {
    const reason = !approved ? rejectAllReason.value : undefined
    // Audit each submitted item
    const submittedItems = todaySchedule.value.items.filter(i => i.status === 'SUBMITTED')
    for (const item of submittedItems) {
      await auditItem(item.itemId, {
        approved,
        userToken: roomStore.userToken,
        reason
      })
    }
    ElMessage.success(approved ? '全部通过' : '全部驳回')
    showRejectAllDialog.value = false
    rejectAllReason.value = ''
    await loadData()
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  } finally {
    auditingAll.value = false
  }
}

async function loadData() {
  loading.value = true
  try {
    const res = await getTodaySchedule()
    todaySchedule.value = res.data
  } catch (err: any) {
    todaySchedule.value = null
    if (!err.message?.includes('没有')) {
      ElMessage.error(err.message || '加载失败')
    }
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadData()
})
</script>

<style scoped>
.schedule-page {
  padding: 0;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
  flex-wrap: wrap;
  gap: 12px;
}

.header-left {
  display: flex;
  align-items: center;
  gap: 16px;
  flex-wrap: wrap;
}

.page-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 22px;
  color: #303133;
  margin: 0;
}

.header-meta {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
  color: #606266;
}

.meta-sep {
  color: #dcdfe6;
}

.header-actions {
  display: flex;
  gap: 8px;
}

.schedule-meta {
  margin-bottom: 16px;
}

.schedule-card {
  border-radius: 8px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
  font-size: 15px;
}

.task-count {
  margin-left: auto;
  font-size: 13px;
  color: #909399;
}

.reject-reason {
  color: #F56C6C;
  font-size: 13px;
}

.completed-text {
  display: flex;
  justify-content: center;
}

.rejected-text {
  color: #909399;
  font-size: 13px;
}
</style>

<style>
/* Global class for backlog rows */
.backlog-row {
  background-color: #fef0f0 !important;
}
</style>
