<template>
  <div class="notifications-page" v-loading="loading">
    <!-- Page header -->
    <div class="page-header">
      <h2 class="page-title">
        <el-icon :size="22"><Bell /></el-icon>
        消息中心
        <el-badge :value="appStore.unreadCount" :hidden="appStore.unreadCount === 0" :max="99" class="title-badge" />
      </h2>
      <div class="header-actions">
        <el-switch
          v-model="unreadOnly"
          active-text="仅未读"
          @change="handleFilterChange"
        />
        <el-button type="primary" plain :disabled="appStore.unreadCount === 0" @click="handleMarkAllRead">
          <el-icon><Check /></el-icon>
          全部已读
        </el-button>
      </div>
    </div>

    <!-- Notifications table -->
    <el-card shadow="hover" class="notif-card">
      <el-table
        :data="notifications"
        style="width: 100%"
        :row-class-name="notifRowClass"
        @row-click="handleRowClick"
      >
        <el-table-column width="50" align="center">
          <template #default="{ row }">
            <el-icon :size="16" :color="row.isRead ? '#C0C4CC' : '#409eff'">
              <Message v-if="!row.isRead" />
              <Check v-else />
            </el-icon>
          </template>
        </el-table-column>

        <el-table-column label="类型" width="110" align="center">
          <template #default="{ row }">
            <el-tag :type="notifTypeTag(row.type)" size="small">
              {{ notifTypeText(row.type) }}
            </el-tag>
          </template>
        </el-table-column>

        <el-table-column prop="title" label="标题" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <span :class="{ 'unread-title': !row.isRead }">{{ row.title }}</span>
          </template>
        </el-table-column>

        <el-table-column label="内容预览" min-width="250" show-overflow-tooltip>
          <template #default="{ row }">
            {{ row.content || '-' }}
          </template>
        </el-table-column>

        <el-table-column label="时间" width="170" align="center" sortable>
          <template #default="{ row }">
            {{ formatTime(row.createdAt) }}
          </template>
        </el-table-column>

        <el-table-column label="操作" width="100" align="center" fixed="right">
          <template #default="{ row }">
            <el-button
              v-if="!row.isRead"
              type="primary"
              text
              size="small"
              @click.stop="handleMarkRead(row)"
            >
              标为已读
            </el-button>
            <span v-else class="read-text">已读</span>
          </template>
        </el-table-column>
      </el-table>

      <el-empty v-if="!loading && notifications.length === 0" description="暂无消息" :image-size="100" />

      <!-- Pagination -->
      <div class="pagination-wrapper" v-if="total > 0">
        <el-pagination
          v-model:current-page="currentPage"
          v-model:page-size="pageSize"
          :total="total"
          :page-sizes="[10, 20, 50]"
          layout="total, sizes, prev, pager, next, jumper"
          @current-change="loadNotifications"
          @size-change="loadNotifications"
        />
      </div>
    </el-card>

    <!-- Notification detail drawer -->
    <el-drawer
      v-model="detailDrawerVisible"
      title="消息详情"
      size="450px"
      direction="rtl"
    >
      <template v-if="selectedNotif">
        <div class="notif-detail">
          <div class="detail-header">
            <el-tag :type="notifTypeTag(selectedNotif.type)" size="default">
              {{ notifTypeText(selectedNotif.type) }}
            </el-tag>
            <span class="detail-time">{{ formatTime(selectedNotif.createdAt) }}</span>
          </div>
          <h3 class="detail-title">{{ selectedNotif.title }}</h3>
          <el-divider />
          <div class="detail-content">
            {{ selectedNotif.content || '暂无详细内容' }}
          </div>
          <div class="detail-actions" v-if="!selectedNotif.isRead">
            <el-button type="primary" @click="handleMarkRead(selectedNotif!)">
              标记为已读
            </el-button>
          </div>
        </div>
      </template>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { Bell, Message, Check } from '@element-plus/icons-vue'
import { getNotifications, markRead } from '@/api/notification'
import { getUnreadCount as getUnreadCountApi } from '@/api/notification'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import type { NotificationResponse } from '@/types/api'

const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const loading = ref(true)
const unreadOnly = ref(false)
const currentPage = ref(1)
const pageSize = ref(20)
const total = ref(0)
const notifications = ref<NotificationResponse[]>([])

const detailDrawerVisible = ref(false)
const selectedNotif = ref<NotificationResponse | null>(null)

function notifTypeTag(type: string) {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: 'primary',
    ITEM_SUBMITTED: 'success',
    ITEM_APPROVED: 'success',
    ITEM_REJECTED: 'danger',
    REQUEST_CREATED: 'warning',
    REQUEST_APPROVED: 'success',
    REQUEST_REJECTED: 'danger',
    PUNISHMENT: 'danger',
    SCHEDULE_REMINDER: 'info',
    SYSTEM: 'info'
  }
  return map[type] || 'info'
}

function notifTypeText(type: string) {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: '任务分配',
    ITEM_SUBMITTED: '任务提交',
    ITEM_APPROVED: '审核通过',
    ITEM_REJECTED: '审核驳回',
    REQUEST_CREATED: '新申请',
    REQUEST_APPROVED: '申请通过',
    REQUEST_REJECTED: '申请拒绝',
    PUNISHMENT: '违约提醒',
    SCHEDULE_REMINDER: '任务提醒',
    SYSTEM: '系统消息'
  }
  return map[type] || type
}

function notifRowClass({ row }: { row: NotificationResponse }) {
  return row.isRead ? '' : 'unread-row'
}

function formatTime(dateStr: string) {
  if (!dateStr) return ''
  const d = new Date(dateStr)
  const now = new Date()
  const diff = now.getTime() - d.getTime()
  const oneDay = 24 * 60 * 60 * 1000

  if (diff < 60 * 1000) return '刚刚'
  if (diff < 60 * 60 * 1000) return `${Math.floor(diff / 60000)} 分钟前`
  if (diff < oneDay) return `${Math.floor(diff / 3600000)} 小时前`
  if (diff < 2 * oneDay) return '昨天'

  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')} ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
}

function handleRowClick(row: NotificationResponse) {
  selectedNotif.value = row
  detailDrawerVisible.value = true
}

function handleFilterChange() {
  currentPage.value = 1
  loadNotifications()
}

async function handleMarkRead(row: NotificationResponse) {
  try {
    await markRead(row.id)
    row.isRead = true
    appStore.setUnreadCount(Math.max(0, appStore.unreadCount - 1))
    ElMessage.success('已标记为已读')
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function handleMarkAllRead() {
  try {
    // Mark each unread notification
    const unreadIds = notifications.value
      .filter(n => !n.isRead)
      .map(n => n.id)

    for (const id of unreadIds) {
      await markRead(id)
    }

    notifications.value.forEach(n => { n.isRead = true })
    appStore.setUnreadCount(0)
    ElMessage.success('全部已读')
  } catch (err: any) {
    ElMessage.error(err.message || '操作失败')
  }
}

async function loadNotifications() {
  loading.value = true
  try {
    const res = await getNotifications(currentPage.value, pageSize.value)
    if (res.data) {
      notifications.value = res.data.items || []
      total.value = res.data.total || 0
      appStore.setUnreadCount(res.data.unreadCount || 0)
    }
  } catch (err: any) {
    ElMessage.error(err.message || '加载失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (!roomStore.isLoggedIn) {
    router.push('/pc/join')
    return
  }
  loadNotifications()
})
</script>

<style scoped>
.notifications-page {
  padding: 0;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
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

.title-badge {
  margin-left: 4px;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 16px;
}

.notif-card {
  border-radius: 8px;
}

.unread-title {
  font-weight: 600;
  color: #303133;
}

.read-text {
  color: #C0C4CC;
  font-size: 13px;
}

.pagination-wrapper {
  display: flex;
  justify-content: center;
  padding: 16px 0 0;
}

.notif-detail {
  padding: 0;
}

.detail-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 8px;
}

.detail-time {
  font-size: 13px;
  color: #909399;
}

.detail-title {
  font-size: 18px;
  color: #303133;
  margin: 8px 0 0;
}

.detail-content {
  font-size: 14px;
  color: #606266;
  line-height: 1.8;
  white-space: pre-wrap;
}

.detail-actions {
  margin-top: 24px;
  display: flex;
  justify-content: center;
}
</style>

<style>
.unread-row {
  background-color: #f0f7ff !important;
}
</style>
