<template>
  <div class="dashboard-page" v-loading="loading">
    <!-- Welcome header -->
    <div class="welcome-header">
      <h2 class="welcome-title">
        欢迎回来，{{ roomStore.displayName }}
        <el-tag size="small" :type="roomStore.isCreator ? 'danger' : 'primary'" style="margin-left: 8px;">
          {{ roomStore.isCreator ? '创建者' : '成员' }}
        </el-tag>
      </h2>
      <span class="welcome-date">{{ currentDate }}</span>
    </div>

    <!-- Statistics cards -->
    <el-row :gutter="16" class="stats-row">
      <el-col :span="6">
        <el-card shadow="hover" class="stat-card">
          <el-statistic title="今日任务" :value="scheduleStats.todayTasks">
            <template #suffix>
              <el-tag :type="scheduleStats.completed === scheduleStats.todayTasks && scheduleStats.todayTasks > 0 ? 'success' : 'warning'" size="small">
                {{ scheduleStats.completed }}/{{ scheduleStats.todayTasks }}
              </el-tag>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card shadow="hover" class="stat-card">
          <el-statistic title="完成率" :value="completionRate" suffix="%">
            <template #prefix>
              <el-icon :size="20" color="#67C23A"><CircleCheck /></el-icon>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card shadow="hover" class="stat-card">
          <el-statistic title="我的违约" :value="personalStats.totalViolations">
            <template #prefix>
              <el-icon :size="20" color="#F56C6C"><WarningFilled /></el-icon>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card shadow="hover" class="stat-card">
          <el-statistic title="待审核" :value="pendingAuditCount">
            <template #prefix>
              <el-icon :size="20" color="#E6A23C"><Clock /></el-icon>
            </template>
          </el-statistic>
        </el-card>
      </el-col>
    </el-row>

    <!-- Main content row -->
    <el-row :gutter="16" class="content-row">
      <!-- Left: Today's schedule -->
      <el-col :span="14">
        <el-card shadow="hover" class="content-card">
          <template #header>
            <div class="card-header">
              <el-icon><List /></el-icon>
              <span>今日打扫任务</span>
              <el-tag
                v-if="todaySchedule"
                :type="scheduleStatusTag"
                size="small"
                style="margin-left: 8px;"
              >
                {{ scheduleStatusText }}
              </el-tag>
            </div>
          </template>

          <div v-if="todaySchedule" class="schedule-content">
            <!-- Backlog alert -->
            <el-alert
              v-if="todaySchedule.isBacklog"
              title="注意：这是补欠的任务，请尽快完成"
              type="error"
              :closable="false"
              show-icon
              class="backlog-alert"
            />

            <!-- Assigned member info -->
            <el-descriptions :column="2" border size="small" class="schedule-desc">
              <el-descriptions-item label="负责人">
                {{ todaySchedule.assignedMember.displayName }}
              </el-descriptions-item>
              <el-descriptions-item label="日期">
                {{ todaySchedule.scheduleDate }}
              </el-descriptions-item>
              <el-descriptions-item label="周期">
                {{ todaySchedule.period }}
              </el-descriptions-item>
              <el-descriptions-item label="状态">
                <el-tag :type="scheduleStatusTag" size="small">{{ scheduleStatusText }}</el-tag>
              </el-descriptions-item>
            </el-descriptions>

            <!-- Items list -->
            <div class="items-section">
              <h4 class="section-subtitle">任务清单</h4>
              <div class="items-list">
                <div
                  v-for="item in todaySchedule.items"
                  :key="item.itemId"
                  class="item-row"
                >
                  <div class="item-info">
                    <el-tag
                      :type="itemSourceTag(item.source)"
                      size="small"
                      class="item-tag"
                    >
                      {{ item.source === 'TEMPLATE' ? '模板' : '追加' }}
                    </el-tag>
                    <span class="item-name">{{ item.itemName }}</span>
                  </div>
                  <el-tag
                    :type="itemStatusTag(item.status)"
                    size="small"
                  >
                    {{ itemStatusText(item.status) }}
                  </el-tag>
                </div>
              </div>
            </div>

            <!-- Quick actions for assignee -->
            <div class="quick-actions" v-if="isAssignee">
              <el-button
                type="primary"
                size="small"
                :disabled="allSubmitted"
                @click="$router.push('/pc/schedule')"
              >
                <el-icon><Edit /></el-icon>
                去提交任务
              </el-button>
            </div>
          </div>

          <!-- No schedule -->
          <el-empty v-else description="今日无打扫任务" :image-size="100">
            <template #default>
              <span class="no-schedule-tip">今天没有安排打扫任务，享受轻松的一天吧</span>
            </template>
          </el-empty>
        </el-card>
      </el-col>

      <!-- Right column -->
      <el-col :span="10">
        <!-- Recent notifications -->
        <el-card shadow="hover" class="content-card">
          <template #header>
            <div class="card-header">
              <el-icon><Bell /></el-icon>
              <span>最近消息</span>
              <el-button type="primary" text size="small" style="margin-left: auto;" @click="$router.push('/pc/notifications')">
                查看全部
              </el-button>
            </div>
          </template>
          <el-timeline v-if="recentNotifications.length > 0">
            <el-timeline-item
              v-for="notif in recentNotifications"
              :key="notif.id"
              :timestamp="formatTime(notif.createdAt)"
              placement="top"
            >
              <span :class="{ 'unread-notif': !notif.isRead }">{{ notif.title }}</span>
            </el-timeline-item>
          </el-timeline>
          <el-empty v-else description="暂无消息" :image-size="60" />
        </el-card>

        <!-- Quick actions -->
        <el-card shadow="hover" class="content-card quick-actions-card">
          <template #header>
            <div class="card-header">
              <el-icon><Opportunity /></el-icon>
              <span>快捷操作</span>
            </div>
          </template>
          <div class="quick-action-grid">
            <el-button @click="$router.push('/pc/requests?tab=create')">
              <el-icon><Document /></el-icon>
              请假申请
            </el-button>
            <el-button @click="$router.push('/pc/requests?tab=create')">
              <el-icon><Clock /></el-icon>
              延期申请
            </el-button>
            <el-button @click="$router.push('/pc/requests?tab=create')">
              <el-icon><Switch /></el-icon>
              换班申请
            </el-button>
            <el-button @click="$router.push('/pc/requests?tab=create')">
              <el-icon><Top /></el-icon>
              提前打扫
            </el-button>
            <!-- <el-button @click="$router.push('/pc/requests?tab=create')">
              <el-icon><VideoPause /></el-icon>
              暂停申请
            </el-button> -->
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- Active pauses banner -->
    <div v-if="activePauses.length > 0" class="pauses-section">
      <el-alert
        v-for="pause in activePauses"
        :key="pause.id"
        :title="`房间暂停：${pause.startDate} ~ ${pause.endDate}（由 ${pause.requesterName} 发起）`"
        type="warning"
        :closable="false"
        show-icon
        class="pause-alert"
      />
    </div>

    <!-- Member status overview -->
    <el-card shadow="hover" class="content-card member-card">
      <template #header>
        <div class="card-header">
          <el-icon><UserFilled /></el-icon>
          <span>成员概况</span>
        </div>
      </template>
      <el-table :data="memberStatsList" size="small" :empty-text="'暂无数据'">
        <el-table-column prop="displayName" label="成员" min-width="100" />
        <el-table-column prop="totalCompleted" label="完成数" width="80" align="center" sortable />
        <el-table-column prop="totalViolations" label="违约数" width="80" align="center" sortable>
          <template #default="{ row }">
            <span :style="{ color: row.totalViolations > 0 ? '#F56C6C' : '#67C23A' }">
              {{ row.totalViolations }}
            </span>
          </template>
        </el-table-column>
        <el-table-column prop="totalAuditCount" label="审核数" width="80" align="center" sortable />
        <el-table-column prop="totalLeaveCount" label="请假次数" width="80" align="center" sortable />
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import { getTodaySchedule } from '@/api/schedule'
import { getNotifications } from '@/api/notification'
import { getMemberStatsList } from '@/api/statistics'
import { getActivePauses } from '@/api/vacationPause'
import type {
  TodayScheduleResponse, NotificationResponse,
  MemberStatsResponse, VacationPauseResponse
} from '@/types/api'
import {
  CircleCheck, WarningFilled, Clock, List, Bell,
  Opportunity, Document, Switch, Top, UserFilled,
  Edit
} from '@element-plus/icons-vue'

const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const loading = ref(true)
const todaySchedule = ref<TodayScheduleResponse | null>(null)
const recentNotifications = ref<NotificationResponse[]>([])
const memberStatsList = ref<MemberStatsResponse[]>([])
const activePauses = ref<VacationPauseResponse[]>([])
const personalStats = ref<MemberStatsResponse>({
  memberId: 0, displayName: '', totalCompleted: 0,
  totalViolations: 0, totalAuditCount: 0, totalRejectedCount: 0,
  totalLeaveCount: 0
})

const currentDate = computed(() => {
  const d = new Date()
  return `${d.getFullYear()}年${d.getMonth() + 1}月${d.getDate()}日`
})

const scheduleStats = computed(() => {
  if (!todaySchedule.value) {
    return { todayTasks: 0, completed: 0 }
  }
  const items = todaySchedule.value.items
  return {
    todayTasks: items.length,
    completed: items.filter(i => i.status === 'COMPLETED').length
  }
})

const completionRate = computed(() => {
  const total = memberStatsList.value.reduce((sum, m) => sum + m.totalCompleted, 0)
  const assigned = memberStatsList.value.reduce((sum, m) => sum + m.totalAuditCount + m.totalCompleted, 0)
  if (assigned === 0) return 0
  return Math.round((total / assigned) * 100)
})

const pendingAuditCount = computed(() => {
  if (!todaySchedule.value) return 0
  return todaySchedule.value.items.filter(i => i.status === 'SUBMITTED').length
})

const isAssignee = computed(() => {
  if (!todaySchedule.value) return false
  return todaySchedule.value.assignedMember.memberId === roomStore.memberId
})

const allSubmitted = computed(() => {
  if (!todaySchedule.value) return true
  return todaySchedule.value.items.every(i => i.status !== 'PENDING')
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

function itemSourceTag(source: string) {
  return source === 'TEMPLATE' ? 'primary' : 'success'
}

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

function formatTime(dateStr: string) {
  if (!dateStr) return ''
  const d = new Date(dateStr)
  return `${d.getMonth() + 1}/${d.getDate()} ${d.getHours()}:${String(d.getMinutes()).padStart(2, '0')}`
}

async function loadData() {
  loading.value = true
  try {
    const [scheduleRes, notifRes, statsRes, pauseRes] = await Promise.all([
      getTodaySchedule().catch(() => ({ data: null })),
      getNotifications(1, 5).catch(() => ({ data: { items: [], total: 0, unreadCount: 0 } })),
      getMemberStatsList().catch(() => ({ data: [] })),
      getActivePauses().catch(() => ({ data: [] }))
    ])

    todaySchedule.value = scheduleRes.data
    if (notifRes.data) {
      recentNotifications.value = notifRes.data.items || []
      appStore.setUnreadCount(notifRes.data.unreadCount || 0)
    }
    memberStatsList.value = statsRes.data || []
    activePauses.value = pauseRes.data || []

    // Find personal stats
    const myStats = memberStatsList.value.find(m => m.memberId === roomStore.memberId)
    if (myStats) {
      personalStats.value = myStats
    }
  } catch (err) {
    // Silently handle - UI shows empty states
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
.dashboard-page {
  padding: 0;
}

.welcome-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}

.welcome-title {
  font-size: 22px;
  color: #303133;
  margin: 0;
  display: flex;
  align-items: center;
}

.welcome-date {
  color: #909399;
  font-size: 14px;
}

.stats-row {
  margin-bottom: 16px;
}

.stat-card {
  border-radius: 8px;
}

.stat-card .el-statistic {
  text-align: center;
}

.content-row {
  margin-bottom: 16px;
}

.content-card {
  margin-bottom: 16px;
  border-radius: 8px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
  font-size: 15px;
}

.backlog-alert {
  margin-bottom: 12px;
}

.schedule-desc {
  margin-bottom: 16px;
}

.section-subtitle {
  font-size: 14px;
  color: #606266;
  margin-bottom: 8px;
}

.items-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.item-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 8px 12px;
  background: #f5f7fa;
  border-radius: 6px;
}

.item-info {
  display: flex;
  align-items: center;
  gap: 8px;
}

.item-name {
  font-size: 14px;
  color: #303133;
}

.quick-actions {
  margin-top: 16px;
}

.no-schedule-tip {
  color: #909399;
  font-size: 13px;
}

.quick-action-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 8px;
}

.quick-action-grid .el-button {
  justify-content: flex-start;
}

.unread-notif {
  font-weight: 600;
  color: #303133;
}

.pauses-section {
  margin-bottom: 16px;
}

.pause-alert {
  margin-bottom: 8px;
}

.member-card {
  margin-bottom: 16px;
  border-radius: 8px;
}
</style>
