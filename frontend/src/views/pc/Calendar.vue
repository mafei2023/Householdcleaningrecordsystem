<template>
  <div class="calendar-page" v-loading="loading">
    <!-- View controls -->
    <div class="calendar-controls">
      <div class="controls-left">
        <el-radio-group v-model="viewMode" size="default">
          <el-radio-button value="month">月视图</el-radio-button>
          <el-radio-button value="week">周视图</el-radio-button>
          <el-radio-button value="day">日视图</el-radio-button>
        </el-radio-group>
      </div>
      <div class="controls-center">
        <el-button-group>
          <el-button @click="navigatePrev">
            <el-icon><ArrowLeft /></el-icon>
          </el-button>
          <el-button @click="goToToday" type="primary" plain>今天</el-button>
          <el-button @click="navigateNext">
            <el-icon><ArrowRight /></el-icon>
          </el-button>
        </el-button-group>
        <span class="current-date-label">{{ currentDateLabel }}</span>
      </div>
      <div class="controls-right">
        <el-button @click="handleExport" plain>
          <el-icon><Printer /></el-icon>
          打印视图
        </el-button>
      </div>
    </div>

    <!-- Calendar -->
    <div class="calendar-wrapper">
      <el-calendar v-model="selectedDate" v-if="viewMode === 'month'">
        <template #header="{ date }">
          <span>{{ formatDayHeader(date) }}</span>
        </template>
        <template #date-cell="{ data }">
          <div class="calendar-day" @click="openDayDetail(data)">
            <div class="day-header">
              <span class="day-number" :class="{ 'is-today': isToday(data.date) }">
                {{ data.date.getDate() }}
              </span>
            </div>
            <div class="day-content" v-if="getDayInfo(data.date)">
              <div class="day-member">
                <el-tag
                  :type="getDayStatusType(data.date)"
                  size="small"
                  class="day-tag"
                >
                  {{ getDayStatusText(data.date) }}
                </el-tag>
              </div>
              <div class="day-member-name" v-if="getDayInfo(data.date)?.assignedMemberName">
                {{ getDayInfo(data.date)?.assignedMemberName }}
              </div>
              <div class="day-progress" v-if="getDayInfo(data.date)?.itemCount">
                <el-progress
                  :percentage="getDayProgress(data.date)"
                  :stroke-width="4"
                  :show-text="false"
                  :color="getDayStatusColor(data.date)"
                />
              </div>
              <div class="day-backlog" v-if="getDayInfo(data.date)?.isBacklog">
                <el-icon color="#F56C6C"><WarningFilled /></el-icon>
              </div>
            </div>
          </div>
        </template>
      </el-calendar>

      <!-- Week/Day view placeholder -->
      <el-empty v-if="viewMode !== 'month'" description="周视图和日视图开发中" :image-size="120" />
    </div>

    <!-- Legend -->
    <div class="calendar-legend">
      <div class="legend-item">
        <span class="legend-dot completed"></span>
        <span>已完成</span>
      </div>
      <div class="legend-item">
        <span class="legend-dot pending"></span>
        <span>待打扫</span>
      </div>
      <div class="legend-item">
        <span class="legend-dot overdue"></span>
        <span>已逾期</span>
      </div>
      <div class="legend-item">
        <span class="legend-dot paused"></span>
        <span>已暂停</span>
      </div>
      <div class="legend-item">
        <span class="legend-dot noschedule"></span>
        <span>无任务</span>
      </div>
    </div>

    <!-- Day detail drawer -->
    <el-drawer
      v-model="drawerVisible"
      title="日程详情"
      size="400px"
      direction="rtl"
    >
      <template v-if="selectedDayInfo">
        <el-descriptions :column="1" border size="small">
          <el-descriptions-item label="日期">{{ selectedDateStr }}</el-descriptions-item>
          <el-descriptions-item label="状态">
            <el-tag :type="getDayStatusType(selectedDayInfo.date)">
              {{ getDayStatusText(selectedDayInfo.date) }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="负责人">
            {{ selectedDayInfo?.assignedMemberName || '未分配' }}
          </el-descriptions-item>
          <el-descriptions-item label="任务数">
            {{ selectedDayInfo?.itemCount || 0 }}
          </el-descriptions-item>
          <el-descriptions-item label="已完成">
            {{ selectedDayInfo?.completedCount || 0 }}
          </el-descriptions-item>
          <el-descriptions-item label="是否补欠">
            <el-tag :type="selectedDayInfo?.isBacklog ? 'danger' : 'success'" size="small">
              {{ selectedDayInfo?.isBacklog ? '是' : '否' }}
            </el-tag>
          </el-descriptions-item>
          <el-descriptions-item label="是否暂停">
            <el-tag :type="selectedDayInfo?.hasPause ? 'warning' : 'success'" size="small">
              {{ selectedDayInfo?.hasPause ? '是' : '否' }}
            </el-tag>
          </el-descriptions-item>
        </el-descriptions>

        <el-divider />

        <div class="drawer-actions">
          <el-button
            type="primary"
            @click="viewFullSchedule"
            :disabled="!selectedDayInfo?.scheduleId"
          >
            <el-icon><View /></el-icon>
            查看完整任务
          </el-button>
        </div>
      </template>
      <el-empty v-else description="该日期无任务数据" :image-size="80" />
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import {
  ArrowLeft, ArrowRight, Printer, WarningFilled, View
} from '@element-plus/icons-vue'
import { getCalendar } from '@/api/schedule'
import { useRoomStore } from '@/stores/room'
import type { CalendarDayResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(true)
const viewMode = ref<'month' | 'week' | 'day'>('month')
const selectedDate = ref(new Date())
const currentYear = ref(new Date().getFullYear())
const currentMonth = ref(new Date().getMonth() + 1)
const calendarData = ref<Map<string, CalendarDayResponse>>(new Map())

const drawerVisible = ref(false)
const selectedDayInfo = ref<CalendarDayResponse | null>(null)
const selectedDateStr = ref('')

const currentDateLabel = computed(() => {
  return `${currentYear.value}年 ${currentMonth.value}月`
})

function formatDayHeader(date: string) {
  const map: Record<string, string> = {
    'Sun': '日', 'Mon': '一', 'Tue': '二', 'Wed': '三',
    'Thu': '四', 'Fri': '五', 'Sat': '六'
  }
  return map[date] || date
}

function formatDateKey(date: Date): string {
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

function isToday(date: Date): boolean {
  const today = new Date()
  return date.getFullYear() === today.getFullYear() &&
    date.getMonth() === today.getMonth() &&
    date.getDate() === today.getDate()
}

function getDayInfo(date: Date): CalendarDayResponse | undefined {
  const key = formatDateKey(date)
  return calendarData.value.get(key)
}

function getDayStatusType(date: Date): '' | 'success' | 'warning' | 'danger' | 'info' {
  const info = getDayInfo(date)
  if (!info || !info.status) return ''
  const map: Record<string, '' | 'success' | 'warning' | 'danger' | 'info'> = {
    COMPLETED: 'success',
    PENDING: 'warning',
    SUBMITTED: '',
    OVERDUE: 'danger',
    PAUSED: 'info'
  }
  return map[info.status] || ''
}

function getDayStatusText(date: Date): string {
  const info = getDayInfo(date)
  if (!info || !info.status) return '无'
  const map: Record<string, string> = {
    COMPLETED: '已完成', PENDING: '待打扫', SUBMITTED: '已提交',
    OVERDUE: '已逾期', PAUSED: '已暂停'
  }
  return map[info.status] || info.status
}

function getDayStatusColor(date: Date): string {
  const info = getDayInfo(date)
  if (!info || !info.status) return '#909399'
  const map: Record<string, string> = {
    COMPLETED: '#67C23A', PENDING: '#E6A23C', SUBMITTED: '#409EFF',
    OVERDUE: '#F56C6C', PAUSED: '#909399'
  }
  return map[info.status] || '#909399'
}

function getDayProgress(date: Date): number {
  const info = getDayInfo(date)
  if (!info || !info.itemCount || info.itemCount === 0) return 0
  return Math.round(((info.completedCount || 0) / info.itemCount) * 100)
}

function navigatePrev() {
  if (currentMonth.value === 1) {
    currentYear.value--
    currentMonth.value = 12
  } else {
    currentMonth.value--
  }
  selectedDate.value = new Date(currentYear.value, currentMonth.value - 1, 1)
  loadCalendarData()
}

function navigateNext() {
  if (currentMonth.value === 12) {
    currentYear.value++
    currentMonth.value = 1
  } else {
    currentMonth.value++
  }
  selectedDate.value = new Date(currentYear.value, currentMonth.value - 1, 1)
  loadCalendarData()
}

function goToToday() {
  const today = new Date()
  currentYear.value = today.getFullYear()
  currentMonth.value = today.getMonth() + 1
  selectedDate.value = today
  loadCalendarData()
}

function openDayDetail(data: { date: Date }) {
  const info = getDayInfo(data.date)
  if (!info) return
  selectedDayInfo.value = info
  selectedDateStr.value = formatDateKey(data.date)
  drawerVisible.value = true
}

function viewFullSchedule() {
  if (selectedDayInfo.value?.scheduleId) {
    drawerVisible.value = false
    router.push(`/pc/schedule`)
  }
}

function handleExport() {
  window.print()
}

async function loadCalendarData() {
  loading.value = true
  try {
    const res = await getCalendar(currentYear.value, currentMonth.value)
    const map = new Map<string, CalendarDayResponse>()
    if (res.data?.days) {
      for (const day of res.data.days) {
        map.set(day.date, day)
      }
    }
    calendarData.value = map
  } catch (err: any) {
    ElMessage.error(err.message || '加载日历数据失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadCalendarData()
})
</script>

<style scoped>
.calendar-page {
  padding: 0;
}

.calendar-controls {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
  padding: 12px 16px;
  background: #fff;
  border-radius: 8px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);
  flex-wrap: wrap;
  gap: 12px;
}

.controls-center {
  display: flex;
  align-items: center;
  gap: 12px;
}

.current-date-label {
  font-size: 16px;
  font-weight: 600;
  color: #303133;
}

.calendar-wrapper {
  background: #fff;
  border-radius: 8px;
  padding: 8px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);
  margin-bottom: 16px;
}

.calendar-day {
  min-height: 70px;
  padding: 4px 6px;
  cursor: pointer;
  border-radius: 4px;
  transition: background 0.2s;
}

.calendar-day:hover {
  background: #f0f2f5;
}

.day-header {
  text-align: center;
  margin-bottom: 4px;
}

.day-number {
  font-size: 14px;
  color: #606266;
}

.day-number.is-today {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 24px;
  height: 24px;
  background: #409eff;
  color: #fff;
  border-radius: 50%;
  font-size: 13px;
}

.day-content {
  display: flex;
  flex-direction: column;
  gap: 2px;
  align-items: center;
}

.day-member-name {
  font-size: 11px;
  color: #606266;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 100%;
}

.day-tag {
  font-size: 11px;
  transform: scale(0.85);
}

.day-progress {
  width: 100%;
}

.day-backlog {
  display: flex;
  justify-content: center;
}

.calendar-legend {
  display: flex;
  gap: 20px;
  padding: 12px 16px;
  background: #fff;
  border-radius: 8px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);
  flex-wrap: wrap;
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  color: #606266;
}

.legend-dot {
  width: 12px;
  height: 12px;
  border-radius: 50%;
  display: inline-block;
}

.legend-dot.completed { background: #67C23A; }
.legend-dot.pending { background: #E6A23C; }
.legend-dot.overdue { background: #F56C6C; }
.legend-dot.paused { background: #409EFF; }
.legend-dot.noschedule { background: #C0C4CC; }

.drawer-actions {
  display: flex;
  justify-content: center;
  margin-top: 12px;
}
</style>
