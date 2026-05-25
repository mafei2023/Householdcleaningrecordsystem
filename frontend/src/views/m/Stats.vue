<template>
  <div class="stats-page">
    <van-nav-bar
      title="我的"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    />

    <van-pull-refresh v-model="refreshing" @refresh="onRefresh">
      <div class="user-card">
        <div class="user-avatar">
          <van-icon name="user-o" size="36" color="#fff" />
        </div>
        <div class="user-info">
          <div class="user-name">{{ roomStore.displayName || '未命名' }}</div>
          <div class="user-meta">
            <van-tag :type="roleTagType" size="small">{{ roleLabel }}</van-tag>
            <span class="member-since" v-if="roomStore.roomInfo">
              加入于 {{ formatDate(roomStore.roomInfo.createdAt) }}
            </span>
          </div>
        </div>
      </div>

      <div class="personal-stats" v-if="personalStats">
        <div class="section-title">个人统计</div>
        <div class="stats-grid-3">
          <div class="stat-card">
            <span class="stat-card-value green">{{ personalStats.totalCompleted }}</span>
            <span class="stat-card-label">完成次数</span>
          </div>
          <div class="stat-card">
            <span class="stat-card-value red">{{ personalStats.totalViolations }}</span>
            <span class="stat-card-label">违约次数</span>
          </div>
          <div class="stat-card">
            <span class="stat-card-value blue">{{ personalStats.totalAuditCount }}</span>
            <span class="stat-card-label">审核次数</span>
          </div>
          <div class="stat-card">
            <span class="stat-card-value orange">{{ personalStats.totalRejectedCount }}</span>
            <span class="stat-card-label">被驳回次数</span>
          </div>
          <div class="stat-card">
            <span class="stat-card-value purple">{{ personalStats.totalLeaveCount }}</span>
            <span class="stat-card-label">请假次数</span>
          </div>
        </div>
      </div>

      <div class="room-stats" v-if="roomStats">
        <div class="section-title">房间统计</div>
        <div class="stats-grid-2">
          <div class="stat-card">
            <span class="stat-card-value">{{ roomStats.totalScheduleDays }}</span>
            <span class="stat-card-label">总排期天数</span>
          </div>
          <div class="stat-card">
            <span class="stat-card-value red">{{ roomStats.totalViolations }}</span>
            <span class="stat-card-label">总违约数</span>
          </div>
        </div>
        <div class="completion-rates" v-if="roomStats.itemStats && roomStats.itemStats.length > 0">
          <div class="section-subtitle">项目完成率</div>
          <div
            v-for="item in roomStats.itemStats"
            :key="item.itemName"
            class="completion-item"
          >
            <div class="completion-header">
              <span>{{ item.itemName }}</span>
              <span class="completion-text">{{ Math.round(item.completionRate * 100) }}%</span>
            </div>
            <van-progress
              :percentage="Math.round(item.completionRate * 100)"
              stroke-width="6"
              :color="item.completionRate >= 0.8 ? '#07c160' : item.completionRate >= 0.5 ? '#ff976a' : '#ee0a24'"
            />
          </div>
        </div>
      </div>

      <div class="action-list">
        <div class="section-title">设置</div>
        <van-cell-group inset>
          <van-cell title="房间配置" is-link @click="$router.push('/m/room-config')" />
          <van-cell title="成员统计" is-link @click="showMemberStats = true" />
          <van-cell title="节假日暂停" is-link @click="$router.push('/m/vacation-pause')" />
        </van-cell-group>
      </div>

      <div class="action-list danger-list">
        <van-cell-group inset>
          <van-cell title="退出房间" @click="handleLeaveRoom" />
        </van-cell-group>
      </div>

      <div class="about-section">
        <div class="about-text">家庭卫生打扫记录系统 v1.0.0</div>
      </div>

      <div class="bottom-spacer" />
    </van-pull-refresh>

    <van-popup v-model:show="showMemberStats" position="bottom" round :style="{ height: '60%' }">
      <div class="member-stats-popup">
        <div class="popup-title">成员统计</div>
        <van-pull-refresh v-model="refreshingMembers" @refresh="loadMemberStats">
          <template v-if="memberStatsList.length > 0">
            <div v-for="m in memberStatsList" :key="m.memberId" class="member-stat-item">
              <div class="ms-header">
                <span class="ms-name">{{ m.displayName }}</span>
              </div>
              <div class="ms-row">
                <span>完成: {{ m.totalCompleted }}</span>
                <span>违约: {{ m.totalViolations }}</span>
                <span>审核: {{ m.totalAuditCount }}</span>
              </div>
            </div>
          </template>
          <van-empty v-else description="暂无数据" />
        </van-pull-refresh>
      </div>
    </van-popup>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { showDialog, showToast } from 'vant'
import { getMyStats as getPersonalStats, getRoomStats, getMemberStatsList as getAllMemberStats } from '@/api/statistics'
import { leaveRoom } from '@/api/room'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import type { MemberStatsResponse, RoomStatsResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const refreshing = ref(false)
const personalStats = ref<MemberStatsResponse | null>(null)
const roomStats = ref<RoomStatsResponse | null>(null)
const showMemberStats = ref(false)
const memberStatsList = ref<MemberStatsResponse[]>([])
const refreshingMembers = ref(false)

const roleTagType = computed(() => {
  const r = roomStore.role
  if (r === 'CREATOR') return 'danger'
  if (r === 'ADMIN') return 'warning'
  return 'primary'
})

const roleLabel = computed(() => {
  const map: Record<string, string> = {
    CREATOR: '创建者', ADMIN: '管理员', MEMBER: '成员'
  }
  return map[roomStore.role] || roomStore.role
})

onMounted(() => {
  loadData()
})

async function loadData() {
  await Promise.all([loadPersonalStats(), loadRoom()])
}

async function loadPersonalStats() {
  try {
    const res = await getPersonalStats()
    personalStats.value = res.data
  } catch {
    personalStats.value = null
  }
}

async function loadRoom() {
  try {
    const res = await getRoomStats()
    roomStats.value = res.data
  } catch {
    roomStats.value = null
  }
}

async function loadMemberStats() {
  refreshingMembers.value = true
  try {
    const res = await getAllMemberStats()
    memberStatsList.value = res.data || []
  } catch {
    memberStatsList.value = []
  } finally {
    refreshingMembers.value = false
  }
}

async function onRefresh() {
  await loadData()
  refreshing.value = false
}

async function handleLeaveRoom() {
  try {
    await showDialog({
      title: '退出房间',
      message: '确定要退出当前房间吗？此操作不可撤销。',
      showCancelButton: true,
      confirmButtonText: '确定退出',
      confirmButtonColor: '#ee0a24',
    })
  } catch {
    return
  }

  try {
    await leaveRoom(roomStore.roomCode, roomStore.userToken)
    roomStore.clearAuth()
    appStore.setUnreadCount(0)
    showToast('已退出房间')
    router.replace('/m/join')
  } catch {
    // error handled by interceptor
  }
}

function formatDate(dateStr: string | undefined): string {
  if (!dateStr) return ''
  return dateStr.slice(0, 10)
}
</script>

<style scoped>
.stats-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.user-card {
  background: linear-gradient(135deg, #1989fa, #07c160);
  padding: 24px 16px;
  display: flex;
  align-items: center;
  gap: 16px;
}

.user-avatar {
  width: 56px;
  height: 56px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.2);
  display: flex;
  align-items: center;
  justify-content: center;
}

.user-info {
  flex: 1;
}

.user-name {
  font-size: 20px;
  font-weight: 600;
  color: #fff;
  margin-bottom: 6px;
}

.user-meta {
  display: flex;
  align-items: center;
  gap: 8px;
}

.member-since {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.7);
}

.section-title {
  font-size: 15px;
  font-weight: 600;
  padding: 16px 16px 8px;
}

.section-subtitle {
  font-size: 13px;
  color: var(--van-gray-5);
  padding: 8px 0 4px;
}

.personal-stats,
.room-stats {
  margin-bottom: 8px;
}

.stats-grid-3 {
  display: grid;
  grid-template-columns: 1fr 1fr 1fr;
  gap: 8px;
  padding: 0 16px;
}

.stats-grid-2 {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  padding: 0 16px;
}

.stat-card {
  background: #fff;
  border-radius: 8px;
  padding: 12px 8px;
  text-align: center;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.stat-card-value {
  font-size: 22px;
  font-weight: 700;
}

.stat-card-value.green { color: #07c160; }
.stat-card-value.red { color: #ee0a24; }
.stat-card-value.blue { color: #1989fa; }
.stat-card-value.orange { color: #ff976a; }
.stat-card-value.purple { color: #7232dd; }

.stat-card-label {
  font-size: 11px;
  color: var(--van-gray-5);
}

.completion-rates {
  padding: 0 16px;
}

.completion-item {
  padding: 6px 0;
}

.completion-header {
  display: flex;
  justify-content: space-between;
  font-size: 13px;
  margin-bottom: 4px;
}

.completion-text {
  color: var(--van-gray-5);
}

.action-list {
  margin-top: 12px;
}

.danger-list {
  margin-top: 6px;
}

.danger-list :deep(.van-cell__title) {
  color: #ee0a24;
  text-align: center;
}

.about-section {
  padding: 24px 16px;
  text-align: center;
}

.about-text {
  font-size: 12px;
  color: var(--van-gray-4);
}

.bottom-spacer {
  height: 40px;
}

.member-stats-popup {
  padding: 16px;
}

.popup-title {
  font-size: 16px;
  font-weight: 600;
  text-align: center;
  margin-bottom: 16px;
}

.member-stat-item {
  background: #fff;
  border-radius: 8px;
  padding: 12px 16px;
  margin-bottom: 8px;
}

.ms-header {
  margin-bottom: 6px;
}

.ms-name {
  font-weight: 600;
  font-size: 14px;
}

.ms-row {
  display: flex;
  gap: 16px;
  font-size: 13px;
  color: var(--van-gray-6);
}
</style>
