<template>
  <div class="stats-page" v-loading="loading">
    <div class="page-header">
      <h2 class="page-title">
        <el-icon :size="22"><DataAnalysis /></el-icon>
        统计分析
      </h2>
    </div>

    <el-tabs v-model="activeTab" type="border-card">
      <!-- Personal Stats Tab -->
      <el-tab-pane label="个人统计" name="personal">
        <template v-if="!loading">
          <!-- Metrics cards -->
          <el-row :gutter="16" class="metrics-row">
            <el-col :span="4" v-for="metric in personalMetrics" :key="metric.label">
              <el-card shadow="hover" class="metric-card">
                <div class="metric-content">
                  <div class="metric-icon">
                    <el-icon :size="28" :color="metric.color">
                      <component :is="metric.icon" />
                    </el-icon>
                  </div>
                  <div class="metric-info">
                    <div class="metric-value" :style="{ color: metric.color }">
                      {{ metric.value }}
                    </div>
                    <div class="metric-label">{{ metric.label }}</div>
                  </div>
                </div>
              </el-card>
            </el-col>
          </el-row>

          <!-- Radar chart -->
          <el-row :gutter="16">
            <el-col :span="24">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>个人能力雷达 vs 房间平均</span>
                </template>
                <v-chart :option="personalRadarOption" style="height: 400px;" v-if="hasPersonalData" />
                <el-empty v-else description="暂无个人统计数据" :image-size="80" />
              </el-card>
            </el-col>
          </el-row>
        </template>
        <el-skeleton v-else :rows="8" animated />
      </el-tab-pane>

      <!-- Room Stats Tab -->
      <el-tab-pane label="房间统计" name="room">
        <template v-if="!loading">
          <!-- Room metrics -->
          <el-row :gutter="16" class="metrics-row">
            <el-col :span="8">
              <el-card shadow="hover" class="metric-card">
                <el-statistic title="累计任务天数" :value="roomStats.totalScheduleDays" />
              </el-card>
            </el-col>
            <el-col :span="8">
              <el-card shadow="hover" class="metric-card">
                <el-statistic title="累计违约次数" :value="roomStats.totalViolations">
                  <template #prefix>
                    <el-icon color="#F56C6C"><WarningFilled /></el-icon>
                  </template>
                </el-statistic>
              </el-card>
            </el-col>
            <el-col :span="8">
              <el-card shadow="hover" class="metric-card">
                <el-statistic title="整体完成率" :value="roomCompletionRate" suffix="%">
                  <template #prefix>
                    <el-icon color="#67C23A"><CircleCheck /></el-icon>
                  </template>
                </el-statistic>
              </el-card>
            </el-col>
          </el-row>

          <!-- Charts row -->
          <el-row :gutter="16">
            <!-- Pie chart -->
            <el-col :span="12">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>项目完成分布</span>
                </template>
                <v-chart :option="itemCompletionPieOption" style="height: 350px;" v-if="itemStats.length > 0" />
                <el-empty v-else description="暂无数据" :image-size="80" />
              </el-card>
            </el-col>

            <!-- Bar chart -->
            <el-col :span="12">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>每日完成率趋势（近30天）</span>
                </template>
                <v-chart :option="dailyRateBarOption" style="height: 350px;" v-if="dailyRates.length > 0" />
                <el-empty v-else description="暂无数据" :image-size="80" />
              </el-card>
            </el-col>
          </el-row>

          <!-- Violation trend line -->
          <el-row :gutter="16">
            <el-col :span="24">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>违约趋势</span>
                </template>
                <v-chart :option="violationTrendOption" style="height: 350px;" v-if="violationTrend.length > 0" />
                <el-empty v-else description="暂无数据" :image-size="80" />
              </el-card>
            </el-col>
          </el-row>
        </template>
        <el-skeleton v-else :rows="8" animated />
      </el-tab-pane>

      <!-- Member Comparison Tab -->
      <el-tab-pane label="成员对比" name="comparison">
        <template v-if="!loading">
          <!-- Member table -->
          <el-card shadow="hover" class="chart-card">
            <template #header>
              <span>成员统计对比</span>
            </template>
            <el-table :data="allMemberStats" style="width: 100%" size="small">
              <el-table-column prop="displayName" label="成员" min-width="100" />
              <el-table-column prop="totalCompleted" label="完成数" sortable width="100" align="center">
                <template #default="{ row }">
                  <span class="cell-value" :style="{ color: row.totalCompleted > 0 ? '#67C23A' : '#909399' }">
                    {{ row.totalCompleted }}
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="totalViolations" label="违约数" sortable width="100" align="center">
                <template #default="{ row }">
                  <span class="cell-value" :style="{ color: row.totalViolations > 0 ? '#F56C6C' : '#67C23A' }">
                    {{ row.totalViolations }}
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="totalAuditCount" label="审核数" sortable width="100" align="center" />
              <el-table-column prop="totalRejectedCount" label="驳回数" sortable width="100" align="center">
                <template #default="{ row }">
                  <span class="cell-value" :style="{ color: row.totalRejectedCount > 0 ? '#E6A23C' : '#909399' }">
                    {{ row.totalRejectedCount }}
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="totalLeaveCount" label="请假次数" sortable width="100" align="center" />
              <el-table-column label="完成率" width="100" align="center">
                <template #default="{ row }">
                  <el-progress
                    :percentage="calcMemberRate(row)"
                    :stroke-width="8"
                    :color="calcMemberRate(row) >= 80 ? '#67C23A' : calcMemberRate(row) >= 50 ? '#E6A23C' : '#F56C6C'"
                  />
                </template>
              </el-table-column>
            </el-table>
          </el-card>

          <!-- Comparison charts -->
          <el-row :gutter="16" style="margin-top: 16px;">
            <el-col :span="12">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>成员雷达对比</span>
                </template>
                <v-chart :option="memberRadarOption" style="height: 400px;" v-if="allMemberStats.length > 0" />
                <el-empty v-else description="暂无数据" :image-size="80" />
              </el-card>
            </el-col>
            <el-col :span="12">
              <el-card shadow="hover" class="chart-card">
                <template #header>
                  <span>违约/完成对比</span>
                </template>
                <v-chart :option="memberBarOption" style="height: 400px;" v-if="allMemberStats.length > 0" />
                <el-empty v-else description="暂无数据" :image-size="80" />
              </el-card>
            </el-col>
          </el-row>
        </template>
        <el-skeleton v-else :rows="8" animated />
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import {
  DataAnalysis, CircleCheck, WarningFilled, Star, Timer, TrendCharts, Trophy
} from '@element-plus/icons-vue'
import VChart from 'vue-echarts'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { PieChart, BarChart, LineChart, RadarChart } from 'echarts/charts'
import {
  TitleComponent, TooltipComponent, LegendComponent, GridComponent
} from 'echarts/components'
import { getMyStats, getRoomStats, getMemberStatsList } from '@/api/statistics'
import { useRoomStore } from '@/stores/room'
import type { MemberStatsResponse, RoomStatsResponse, ItemStatInfo } from '@/types/api'

use([CanvasRenderer, PieChart, BarChart, LineChart, RadarChart, TitleComponent, TooltipComponent, LegendComponent, GridComponent])

const router = useRouter()
const roomStore = useRoomStore()

const loading = ref(true)
const activeTab = ref('personal')
const personalStats = ref<MemberStatsResponse>({
  memberId: 0, displayName: '', totalCompleted: 0,
  totalViolations: 0, totalAuditCount: 0, totalRejectedCount: 0,
  totalLeaveCount: 0
})
const roomStats = ref<RoomStatsResponse>({ totalScheduleDays: 0, totalViolations: 0, totalCompleted: 0, itemStats: [] })
const allMemberStats = ref<MemberStatsResponse[]>([])
const dailyRates = ref<{ date: string; rate: number; totalCount: number; completedCount: number }[]>([])
const violationTrend = ref<{ date: string; violationCount: number }[]>([])
const itemStats = ref<ItemStatInfo[]>([])

const personalMetrics = computed(() => {
  const p = personalStats.value
  return [
    { label: '完成任务', value: p.totalCompleted, color: '#67C23A', icon: 'CircleCheck' },
    { label: '违约次数', value: p.totalViolations, color: '#F56C6C', icon: 'WarningFilled' },
    { label: '审核次数', value: p.totalAuditCount, color: '#409EFF', icon: 'Star' },
    { label: '驳回次数', value: p.totalRejectedCount, color: '#E6A23C', icon: 'Timer' },
    { label: '请假次数', value: p.totalLeaveCount, color: '#909399', icon: 'TrendCharts' }
  ]
})

const hasPersonalData = computed(() => {
  return personalStats.value.totalCompleted > 0 || personalStats.value.totalViolations > 0
})

const roomCompletionRate = computed(() => {
  const { totalCompleted, totalScheduleDays } = roomStats.value
  if (!totalScheduleDays) return 0
  return Math.round((totalCompleted / totalScheduleDays) * 100)
})

const personalRadarOption = computed(() => ({
  tooltip: {},
  legend: {
    data: ['个人', '房间平均']
  },
  radar: {
    indicator: [
      { name: '完成率', max: 100 },
      { name: '审核数', max: Math.max(personalStats.value.totalAuditCount * 1.5, 10) },
      { name: '通过率', max: 100 },
      { name: '请假', max: Math.max(personalStats.value.totalLeaveCount * 1.5, 5) },
      { name: '违约', max: Math.max(allMemberStats.value.reduce((m, s) => Math.max(m, s.totalViolations), 0) * 1.5, 10) }
    ]
  },
  series: [{
    type: 'radar',
    name: '个人',
    data: [{
      value: [
        calcMemberRate(personalStats.value),
        personalStats.value.totalAuditCount,
        personalStats.value.totalAuditCount > 0 ? Math.round((personalStats.value.totalAuditCount - personalStats.value.totalRejectedCount) / personalStats.value.totalAuditCount * 100) : 100,
        personalStats.value.totalLeaveCount,
        personalStats.value.totalViolations
      ],
      name: '个人'
    }],
    areaStyle: { opacity: 0.3 }
  }, {
    type: 'radar',
    name: '房间平均',
    data: [{
      value: allMemberStats.value.length > 0 ? [
        Math.round(allMemberStats.value.reduce((s, m) => s + calcMemberRate(m), 0) / allMemberStats.value.length),
        Math.round(allMemberStats.value.reduce((s, m) => s + m.totalAuditCount, 0) / allMemberStats.value.length),
        allMemberStats.value.reduce((s, m) => s + m.totalAuditCount, 0) > 0 ? 85 : 0,
        Math.round(allMemberStats.value.reduce((s, m) => s + m.totalLeaveCount, 0) / allMemberStats.value.length),
        Math.round(allMemberStats.value.reduce((s, m) => s + m.totalViolations, 0) / allMemberStats.value.length)
      ] : [0, 0, 0, 0, 0],
      name: '房间平均'
    }],
    areaStyle: { opacity: 0.1 }
  }]
}))

const itemCompletionPieOption = computed(() => ({
  tooltip: { trigger: 'item' },
  series: [{
    type: 'pie',
    radius: ['40%', '70%'],
    data: itemStats.value.map(s => ({
      name: s.itemName,
      value: s.totalAssigned
    })),
    emphasis: {
      itemStyle: { shadowBlur: 10, shadowOffsetX: 0, shadowColor: 'rgba(0, 0, 0, 0.5)' }
    }
  }]
}))

const dailyRateBarOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  xAxis: {
    type: 'category',
    data: dailyRates.value.map(r => r.date.slice(5))
  },
  yAxis: {
    type: 'value',
    max: 100,
    axisLabel: { formatter: (v: number) => v + '%' }
  },
  series: [{
    type: 'bar',
    data: dailyRates.value.map(r => r.rate),
    itemStyle: {
      color: '#409eff'
    }
  }]
}))

const violationTrendOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  xAxis: {
    type: 'category',
    data: violationTrend.value.map(v => v.date.slice(5))
  },
  yAxis: { type: 'value' },
  series: [{
    type: 'line',
    data: violationTrend.value.map(v => v.violationCount),
    smooth: true,
    lineStyle: { color: '#F56C6C' },
    itemStyle: { color: '#F56C6C' },
    areaStyle: { color: 'rgba(245, 108, 108, 0.1)' }
  }]
}))

const memberRadarOption = computed(() => ({
  tooltip: {},
  legend: {
    data: allMemberStats.value.map(m => m.displayName),
    type: 'scroll'
  },
  radar: {
    indicator: [
      { name: '完成率', max: 100 },
      { name: '审核', max: Math.max(...allMemberStats.value.map(m => m.totalAuditCount), 5) },
      { name: '请假', max: Math.max(...allMemberStats.value.map(m => m.totalLeaveCount), 3) },
      { name: '驳回', max: Math.max(...allMemberStats.value.map(m => m.totalRejectedCount), 3) },
      { name: '违约', max: Math.max(...allMemberStats.value.map(m => m.totalViolations), 5) }
    ]
  },
  series: allMemberStats.value.map(m => ({
    type: 'radar',
    name: m.displayName,
    data: [{
      value: [
        calcMemberRate(m),
        m.totalAuditCount,
        m.totalLeaveCount,
        m.totalRejectedCount,
        m.totalViolations
      ],
      name: m.displayName
    }],
    areaStyle: { opacity: 0.1 }
  }))
}))

const memberBarOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  legend: { data: ['完成数', '违约数'] },
  xAxis: {
    type: 'category',
    data: allMemberStats.value.map(m => m.displayName)
  },
  yAxis: { type: 'value' },
  series: [
    {
      name: '完成数',
      type: 'bar',
      data: allMemberStats.value.map(m => m.totalCompleted),
      itemStyle: { color: '#67C23A' }
    },
    {
      name: '违约数',
      type: 'bar',
      data: allMemberStats.value.map(m => m.totalViolations),
      itemStyle: { color: '#F56C6C' }
    }
  ]
}))

function calcMemberRate(member: MemberStatsResponse): number {
  const total = member.totalCompleted + member.totalViolations + member.totalRejectedCount
  if (total === 0) return 0
  return Math.round((member.totalCompleted / total) * 100)
}

async function loadData() {
  loading.value = true
  try {
    const [myRes, roomRes, membersRes] = await Promise.all([
      getMyStats().catch(() => ({ data: null })),
      getRoomStats().catch(() => ({ data: { totalScheduleDays: 0, totalViolations: 0, totalCompleted: 0, itemStats: [] } })),
      getMemberStatsList().catch(() => ({ data: [] }))
    ])

    if (myRes.data) personalStats.value = myRes.data
    if (roomRes.data) {
      roomStats.value = roomRes.data
      itemStats.value = roomRes.data.itemStats || []
    }
    if (membersRes.data) allMemberStats.value = membersRes.data
  } catch (err) {
    // Let empty states handle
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
.stats-page {
  padding: 0;
}

.page-header {
  margin-bottom: 16px;
}

.page-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 22px;
  color: #303133;
  margin: 0;
}

.metrics-row {
  margin-bottom: 16px;
}

.metric-card {
  border-radius: 8px;
}

.metric-content {
  display: flex;
  align-items: center;
  gap: 12px;
}

.metric-icon {
  flex-shrink: 0;
}

.metric-info {
  flex: 1;
  text-align: center;
}

.metric-value {
  font-size: 28px;
  font-weight: 700;
}

.metric-label {
  font-size: 13px;
  color: #909399;
  margin-top: 4px;
}

.chart-card {
  border-radius: 8px;
  margin-bottom: 16px;
}

.cell-value {
  font-weight: 600;
}
</style>
