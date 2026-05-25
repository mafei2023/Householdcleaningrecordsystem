<template>
  <div class="calendar-page">
    <van-nav-bar
      title="日历"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <div class="calendar-header">
      <van-icon name="arrow-left" size="20" @click="prevMonth" />
      <span class="month-label">{{ currentYear }}年{{ currentMonth }}月</span>
      <van-icon name="arrow" size="20" @click="nextMonth" />
    </div>

    <div class="weekday-row">
      <span v-for="d in weekdays" :key="d" class="weekday-cell">{{ d }}</span>
    </div>

    <div class="calendar-grid" v-if="!loading">
      <div
        v-for="(cell, index) in calendarCells"
        :key="index"
        class="day-cell"
        :class="{
          'is-today': cell.isToday,
          'is-other-month': !cell.isCurrentMonth,
        }"
        @click="handleDayClick(cell)"
      >
        <span class="day-number">{{ cell.day }}</span>
        <span v-if="cell.memberName" class="member-name">{{ cell.memberName }}</span>
        <span
          v-if="cell.statusDot"
          class="status-dot"
          :class="`dot-${cell.statusDot}`"
        />
        <span v-if="cell.isBacklog" class="backlog-indicator">!</span>
      </div>
    </div>

    <div v-else class="loading-placeholder">
      <van-loading size="24" />
      <span>加载中...</span>
    </div>

    <van-popup
      v-model:show="showDayPopup"
      position="bottom"
      round
      :style="{ height: '50%' }"
    >
      <div class="day-detail" v-if="selectedDay">
        <div class="detail-header">
          <span class="detail-date">{{ selectedDay.date }}</span>
          <van-tag v-if="selectedDay.status" :type="dayStatusType(selectedDay.status)">
            {{ selectedDay.status }}
          </van-tag>
        </div>
        <div class="detail-body">
          <div class="detail-row">
            <span class="detail-label">负责人</span>
            <span>{{ selectedDay.assignedMemberName || '未分配' }}</span>
          </div>
          <div class="detail-row">
            <span class="detail-label">进度</span>
            <span>{{ selectedDay.completedCount }}/{{ selectedDay.itemCount }}</span>
          </div>
          <div class="detail-row" v-if="selectedDay.isBacklog">
            <van-tag type="warning" size="small">有积压任务</van-tag>
          </div>
          <div class="detail-row" v-if="selectedDay.hasPause">
            <van-tag type="" size="small" color="#7232dd">节假日暂停</van-tag>
          </div>
        </div>
        <div class="detail-footer">
          <van-button v-if="selectedDay.isToday && selectedDay.scheduleId" type="primary" block @click="goToSchedule">
            查看任务详情
          </van-button>
        </div>
      </div>
    </van-popup>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { getCalendar } from '@/api/schedule'
import type { CalendarDayResponse } from '@/types/api'

const router = useRouter()

const weekdays = ['日', '一', '二', '三', '四', '五', '六']

const currentYear = ref(new Date().getFullYear())
const currentMonth = ref(new Date().getMonth() + 1)
const loading = ref(false)
const calendarData = ref<CalendarDayResponse[]>([])
const showDayPopup = ref(false)
const selectedDay = ref<CalendarCell | null>(null)

const today = new Date()
const todayStr = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`

interface CalendarCell {
  day: number
  date: string
  isCurrentMonth: boolean
  isToday: boolean
  memberName: string | null
  statusDot: string | null
  isBacklog: boolean
  hasPause: boolean
  scheduleId: number | null
}

const calendarCells = computed<CalendarCell[]>(() => {
  const year = currentYear.value
  const month = currentMonth.value

  const firstDay = new Date(year, month - 1, 1)
  const startDayOfWeek = firstDay.getDay()

  const cells: CalendarCell[] = []

  const prevMonthDays = new Date(year, month - 1, 0).getDate()
  for (let i = startDayOfWeek - 1; i >= 0; i--) {
    const d = prevMonthDays - i
    const m = month === 1 ? 12 : month - 1
    const y = month === 1 ? year - 1 : year
    const dateStr = `${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`
    const apiData = calendarData.value.find(cd => cd.date === dateStr)
    cells.push(buildCell(d, dateStr, false, apiData))
  }

  const daysInMonth = new Date(year, month, 0).getDate()
  for (let d = 1; d <= daysInMonth; d++) {
    const dateStr = `${year}-${String(month).padStart(2, '0')}-${String(d).padStart(2, '0')}`
    const apiData = calendarData.value.find(cd => cd.date === dateStr)
    cells.push(buildCell(d, dateStr, true, apiData))
  }

  const totalCells = cells.length
  const remaining = 42 - totalCells
  for (let d = 1; d <= remaining; d++) {
    const m = month === 12 ? 1 : month + 1
    const y = month === 12 ? year + 1 : year
    const dateStr = `${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`
    const apiData = calendarData.value.find(cd => cd.date === dateStr)
    cells.push(buildCell(d, dateStr, false, apiData))
  }

  return cells
})

function buildCell(day: number, date: string, isCurrentMonth: boolean, apiData?: CalendarDayResponse): CalendarCell {
  return {
    day,
    date,
    isCurrentMonth,
    isToday: date === todayStr,
    memberName: apiData?.assignedMemberName || null,
    statusDot: apiData?.status
      ? (apiData.status === 'COMPLETED' ? 'green'
        : apiData.status === 'PENDING' ? 'orange'
        : apiData.status === 'OVERDUE' ? 'red'
        : apiData.status === 'PAUSED' ? 'blue'
        : null)
      : null,
    isBacklog: apiData?.isBacklog || false,
    hasPause: apiData?.hasPause || false,
    scheduleId: apiData?.scheduleId || null,
  }
}

onMounted(() => {
  loadMonth()
})

async function loadMonth() {
  loading.value = true
  try {
    const res = await getCalendar(currentYear.value, currentMonth.value)
    calendarData.value = res.data?.days || []
  } catch {
    calendarData.value = []
  } finally {
    loading.value = false
  }
}

function prevMonth() {
  if (currentMonth.value === 1) {
    currentMonth.value = 12
    currentYear.value--
  } else {
    currentMonth.value--
  }
}

function nextMonth() {
  if (currentMonth.value === 12) {
    currentMonth.value = 1
    currentYear.value++
  } else {
    currentMonth.value++
  }
}

watch([currentYear, currentMonth], () => {
  loadMonth()
})

function handleDayClick(cell: CalendarCell) {
  if (!cell.isCurrentMonth) return
  selectedDay.value = cell
  showDayPopup.value = true
}

function goToSchedule() {
  showDayPopup.value = false
  router.push('/m/schedule')
}

function dayStatusType(status: string): 'success' | 'warning' | 'danger' | 'primary' | '' {
  if (status === 'COMPLETED') return 'success'
  if (status === 'PENDING') return 'warning'
  if (status === 'OVERDUE') return 'danger'
  if (status === 'PAUSED') return 'primary'
  return ''
}

let touchStartX = 0

function onTouchStart(e: TouchEvent) {
  touchStartX = e.touches[0].clientX
}

function onTouchEnd(e: TouchEvent) {
  const diff = touchStartX - e.changedTouches[0].clientX
  if (Math.abs(diff) > 60) {
    if (diff > 0) nextMonth()
    else prevMonth()
  }
}
</script>

<style scoped>
.calendar-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.calendar-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 24px;
  background: #fff;
}

.month-label {
  font-size: 16px;
  font-weight: 600;
}

.weekday-row {
  display: grid;
  grid-template-columns: repeat(7, 1fr);
  background: #fff;
  padding: 8px 0;
  border-bottom: 1px solid var(--van-border-color);
}

.weekday-cell {
  text-align: center;
  font-size: 13px;
  color: var(--van-gray-5);
  padding: 4px 0;
}

.calendar-grid {
  display: grid;
  grid-template-columns: repeat(7, 1fr);
  gap: 1px;
  background: var(--van-border-color);
}

.day-cell {
  aspect-ratio: 1;
  background: #fff;
  padding: 4px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: flex-start;
  position: relative;
  cursor: pointer;
  min-height: 52px;
}

.day-cell.is-other-month {
  background: var(--van-background-2);
  opacity: 0.4;
}

.day-cell.is-today .day-number {
  background: var(--van-primary-color);
  color: #fff;
  border-radius: 50%;
  width: 22px;
  height: 22px;
  display: flex;
  align-items: center;
  justify-content: center;
}

.day-number {
  font-size: 14px;
  font-weight: 500;
}

.member-name {
  font-size: 10px;
  color: var(--van-gray-6);
  margin-top: 2px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 100%;
}

.status-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  margin-top: 2px;
}

.dot-green { background: #07c160; }
.dot-orange { background: #ff976a; }
.dot-red { background: #ee0a24; }
.dot-blue { background: #1989fa; }

.backlog-indicator {
  position: absolute;
  top: 2px;
  right: 4px;
  color: #ee0a24;
  font-size: 10px;
  font-weight: 700;
}

.loading-placeholder {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 80px 0;
  gap: 12px;
  color: var(--van-gray-5);
}

.day-detail {
  padding: 20px 16px;
}

.detail-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.detail-date {
  font-size: 18px;
  font-weight: 600;
}

.detail-body {
  margin-bottom: 20px;
}

.detail-row {
  padding: 8px 0;
  font-size: 14px;
  display: flex;
  align-items: center;
  gap: 8px;
}

.detail-label {
  color: var(--van-gray-5);
  min-width: 60px;
}

.detail-footer {
  padding-top: 16px;
}
</style>
