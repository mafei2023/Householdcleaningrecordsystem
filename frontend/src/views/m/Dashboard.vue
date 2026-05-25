<template>
  <div class="dashboard">
    <van-pull-refresh v-model="refreshing" @refresh="onRefresh">
      <div class="dashboard-content">
        <div class="welcome-card">
          <div class="welcome-header">
            <span class="welcome-name">{{ roomStore.displayName || '用户' }}</span>
            <van-tag :type="statusTagType" size="medium">
              {{ statusText }}
            </van-tag>
          </div>
          <div class="room-info" v-if="roomStore.roomInfo">
            {{ roomStore.roomInfo.roomAlias || roomStore.roomCode }}
          </div>
        </div>

        <div class="today-card" v-if="todaySchedule" @click="$router.push('/m/schedule')">
          <div class="card-title">
            <span>今日任务</span>
            <van-tag :type="scheduleStatusColor" size="small">
              {{ todaySchedule.status }}
            </van-tag>
          </div>
          <div class="card-body">
            <div class="schedule-info">
              <span>日期: {{ todaySchedule.scheduleDate }}</span>
              <span>负责人: {{ todaySchedule.assignedMember?.displayName || '-' }}</span>
            </div>
            <div class="item-progress" v-if="todaySchedule.items.length > 0">
              已完成: {{ completedCount }}/{{ todaySchedule.items.length }}
              <van-progress
                :percentage="completionPercent"
                :color="completionPercent === 100 ? '#07c160' : '#1989fa'"
                stroke-width="6"
              />
            </div>
          </div>
          <div class="card-footer">
            <van-button size="small" type="primary" plain>查看任务</van-button>
          </div>
        </div>

        <div v-else-if="!loadingToday" class="today-card today-empty" @click="$router.push('/m/schedule')">
          <div class="card-title">今日任务</div>
          <div class="card-body">
            <span class="no-schedule-text">今天没有打扫任务</span>
          </div>
        </div>

        <div class="quick-actions">
          <van-grid :column-num="3" :border="false" :gutter="8">
            <van-grid-item
              v-for="action in quickActions"
              :key="action.key"
              :icon="action.icon"
              :text="action.text"
              :icon-color="action.color"
              @click="handleQuickAction(action.key)"
            />
          </van-grid>
        </div>

        <div class="notifications-preview" v-if="recentNotifications.length > 0">
          <div class="section-header">
            <span>最近消息</span>
            <span class="section-link" @click="$router.push('/m/notifications')">全部</span>
          </div>
          <van-cell-group inset>
            <van-cell
              v-for="n in recentNotifications"
              :key="n.id"
              :title="n.title"
              :label="n.content || ''"
              :value="formatRelativeTime(n.createdAt)"
            >
              <template #icon>
                <van-badge :dot="!n.isRead" :offset="[-4, 4]">
                  <van-icon :name="getNotificationIcon(n.type)" :color="getNotificationColor(n.type)" />
                </van-badge>
              </template>
            </van-cell>
          </van-cell-group>
        </div>

        <div class="stats-preview" v-if="myStats">
          <div class="section-header">
            <span>我的统计</span>
          </div>
          <div class="stats-grid">
            <div class="stat-item">
              <span class="stat-value green">{{ myStats.totalCompleted }}</span>
              <span class="stat-label">完成次数</span>
            </div>
            <div class="stat-item">
              <span class="stat-value red">{{ myStats.totalViolations }}</span>
              <span class="stat-label">违约次数</span>
            </div>
          </div>
        </div>

        <div class="bottom-spacer" />
      </div>
    </van-pull-refresh>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { showToast } from 'vant'
import { getTodaySchedule } from '@/api/schedule'
import { getRoomInfo } from '@/api/room'
import { getNotifications } from '@/api/notification'
import { getMyStats } from '@/api/statistics'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import type {
  TodayScheduleResponse,
  NotificationResponse,
  MemberStatsResponse,
} from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const refreshing = ref(false)
const loadingToday = ref(true)
const todaySchedule = ref<TodayScheduleResponse | null>(null)
const recentNotifications = ref<NotificationResponse[]>([])
const myStats = ref<MemberStatsResponse | null>(null)

const statusText = computed(() =>
  roomStore.roomInfo?.status === 'ACTIVE' ? '运行中' : '创建中'
)
const statusTagType = computed(() =>
  roomStore.roomInfo?.status === 'ACTIVE' ? 'success' : 'warning'
)

const completedCount = computed(() =>
  todaySchedule.value?.items.filter(i => i.status === 'APPROVED').length ?? 0
)
const completionPercent = computed(() => {
  if (!todaySchedule.value?.items.length) return 0
  return Math.round((completedCount.value / todaySchedule.value.items.length) * 100)
})

const scheduleStatusColor = computed(() => {
  const s = todaySchedule.value?.status
  if (s === 'COMPLETED') return 'success'
  if (s === 'PENDING') return 'warning'
  if (s === 'OVERDUE') return 'danger'
  if (s === 'PAUSED') return ''
  return 'primary'
})

const quickActions = [
  { key: 'leave', icon: 'user-o', text: '请假', color: '#ff976a' },
  { key: 'defer', icon: 'clock-o', text: '延期', color: '#1989fa' },
  { key: 'swap', icon: 'exchange', text: '换班', color: '#07c160' },
  { key: 'advance', icon: 'arrow-up', text: '提前打扫', color: '#ee0a24' },
  { key: 'pause', icon: 'pause-circle-o', text: '节假日暂停', color: '#f5a623' },
  { key: 'config', icon: 'setting-o', text: '配置修改', color: '#323233' },
]

onMounted(() => {
  loadData()
})

async function loadData() {
  await Promise.all([loadTodaySchedule(), loadNotifications(), loadStats()])
}

async function loadTodaySchedule() {
  loadingToday.value = true
  try {
    const res = await getTodaySchedule()
    todaySchedule.value = res.data
  } catch {
    todaySchedule.value = null
  } finally {
    loadingToday.value = false
  }
}

async function loadNotifications() {
  try {
    const res = await getNotifications(1, 3)
    recentNotifications.value = res.data?.items || []
    if (res.data?.unreadCount !== undefined) {
      appStore.setUnreadCount(res.data.unreadCount)
    }
  } catch {
    // silent fail
  }
}

async function loadStats() {
  try {
    const res = await getMyStats()
    myStats.value = res.data
  } catch {
    // silent fail
  }
}

async function onRefresh() {
  await loadData()
  refreshing.value = false
}

function handleQuickAction(key: string) {
  switch (key) {
    case 'leave':
    case 'defer':
    case 'swap':
    case 'advance':
      router.push({ path: '/m/requests', query: { tab: 'new', type: key } })
      break
    case 'pause':
      router.push('/m/vacation-pause')
      break
    case 'config':
      router.push('/m/room-config')
      break
    default:
      break
  }
}

function getNotificationIcon(type: string): string {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: 'todo-list-o',
    SCHEDULE_COMPLETED: 'checked',
    SCHEDULE_OVERDUE: 'warning-o',
    REQUEST_CREATED: 'comment-o',
    REQUEST_APPROVED: 'passed',
    REQUEST_REJECTED: 'close',
    MEMBER_JOINED: 'friends-o',
    ROOM_ACTIVATED: 'smile-o',
  }
  return map[type] || 'info-o'
}

function getNotificationColor(type: string): string {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: '#1989fa',
    SCHEDULE_COMPLETED: '#07c160',
    SCHEDULE_OVERDUE: '#ee0a24',
    REQUEST_CREATED: '#ff976a',
    REQUEST_APPROVED: '#07c160',
    REQUEST_REJECTED: '#ee0a24',
    MEMBER_JOINED: '#1989fa',
    ROOM_ACTIVATED: '#07c160',
  }
  return map[type] || '#969799'
}

function formatRelativeTime(dateStr: string): string {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  const now = new Date()
  const diffMs = now.getTime() - date.getTime()
  const diffMin = Math.floor(diffMs / 60000)
  if (diffMin < 1) return '刚刚'
  if (diffMin < 60) return `${diffMin}分钟前`
  const diffHour = Math.floor(diffMin / 60)
  if (diffHour < 24) return `${diffHour}小时前`
  const diffDay = Math.floor(diffHour / 24)
  if (diffDay < 30) return `${diffDay}天前`
  return dateStr.slice(0, 10)
}
</script>

<style scoped>
.dashboard {
  min-height: 100vh;
  background: var(--van-background-2);
}

.dashboard-content {
  padding-bottom: 20px;
}

.welcome-card {
  background: linear-gradient(135deg, #1989fa, #07c160);
  color: #fff;
  padding: 20px 16px;
}

.welcome-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}

.welcome-name {
  font-size: 20px;
  font-weight: 600;
}

.room-info {
  font-size: 13px;
  opacity: 0.85;
}

.today-card {
  margin: 12px 16px;
  background: #fff;
  border-radius: 8px;
  padding: 16px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.08);
}

.today-empty {
  opacity: 0.7;
}

.no-schedule-text {
  color: var(--van-gray-5);
  font-size: 14px;
}

.card-title {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 16px;
  font-weight: 600;
  margin-bottom: 12px;
}

.card-body {
  margin-bottom: 12px;
}

.schedule-info {
  display: flex;
  flex-direction: column;
  gap: 4px;
  font-size: 13px;
  color: var(--van-gray-6);
}

.item-progress {
  margin-top: 10px;
  font-size: 13px;
  color: var(--van-gray-6);
}

.card-footer {
  display: flex;
  justify-content: flex-end;
}

.quick-actions {
  margin: 12px 16px;
}

.notifications-preview {
  margin: 12px 16px;
}

.section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0 16px;
  margin-bottom: 8px;
  font-size: 16px;
  font-weight: 600;
}

.section-link {
  font-size: 13px;
  color: var(--van-primary-color);
}

.stats-preview {
  margin: 12px 16px;
}

.stats-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  padding: 0 16px;
}

.stat-item {
  background: #fff;
  border-radius: 8px;
  padding: 16px;
  text-align: center;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.stat-value {
  font-size: 24px;
  font-weight: 700;
}

.stat-value.green { color: #07c160; }
.stat-value.red { color: #ee0a24; }

.stat-label {
  font-size: 12px;
  color: var(--van-gray-5);
}

.bottom-spacer {
  height: 20px;
}

:deep(.van-grid-item__content) {
  padding: 12px 0;
}
</style>
