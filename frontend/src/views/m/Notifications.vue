<template>
  <div class="notifications-page">
    <van-nav-bar
      title="消息"
      left-text="返回"
      left-arrow
      @click-left="$router.back()"
    >
      <template #right>
        <span class="mark-all-btn" @click="handleMarkAllRead">全部已读</span>
      </template>
    </van-nav-bar>

    <van-pull-refresh v-model="refreshing" @refresh="onRefresh">
      <van-list
        v-model:loading="loadingMore"
        :finished="finished"
        finished-text="没有更多了"
        @load="onLoadMore"
        v-if="notifications.length > 0"
      >
        <van-cell-group inset v-for="n in notifications" :key="n.id" style="margin-bottom: 4px">
          <van-cell @click="handleNotificationClick(n)">
            <template #title>
              <div class="notification-title">
                <van-icon
                  :name="getTypeIcon(n.type)"
                  :color="getTypeColor(n.type)"
                  size="18"
                  style="margin-right: 8px"
                />
                <span :class="{ 'unread-title': !n.isRead }">{{ n.title }}</span>
              </div>
            </template>
            <template #label>
              <div class="notification-label">
                <span class="notification-content" v-if="n.content">{{ n.content }}</span>
                <span class="notification-time">{{ formatRelativeTime(n.createdAt) }}</span>
              </div>
            </template>
            <template #right-icon v-if="!n.isRead">
              <van-badge dot />
            </template>
          </van-cell>
        </van-cell-group>
      </van-list>

      <van-empty v-else-if="!firstLoading" description="暂无消息" />
    </van-pull-refresh>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { showToast } from 'vant'
import { getNotifications, markRead, getUnreadCount } from '@/api/notification'
import { useAppStore } from '@/stores/app'
import type { NotificationResponse } from '@/types/api'

const appStore = useAppStore()

const notifications = ref<NotificationResponse[]>([])
const refreshing = ref(false)
const loadingMore = ref(false)
const finished = ref(false)
const firstLoading = ref(true)

let currentPage = 1
const pageSize = 20

onMounted(() => {
  loadNotifications(true)
})

async function loadNotifications(reset: boolean = false) {
  if (reset) {
    currentPage = 1
    finished.value = false
    firstLoading.value = true
  }

  try {
    const res = await getNotifications(currentPage, pageSize)
    const data = res.data

    if (reset) {
      notifications.value = data.items || []
    } else {
      notifications.value.push(...(data.items || []))
    }

    if (data.unreadCount !== undefined) {
      appStore.setUnreadCount(data.unreadCount)
    }

    if (!data.items || data.items.length < pageSize) {
      finished.value = true
    }
  } catch {
    finished.value = true
  } finally {
    refreshing.value = false
    loadingMore.value = false
    firstLoading.value = false
  }
}

function onRefresh() {
  refreshing.value = true
  loadNotifications(true)
}

function onLoadMore() {
  currentPage++
  loadNotifications(false)
}

async function handleNotificationClick(notification: NotificationResponse) {
  if (!notification.isRead) {
    try {
      await markRead(notification.id)
      notification.isRead = true
      appStore.decrementUnread(1)
    } catch {
      // silent fail
    }
  }
}

async function handleMarkAllRead() {
  if (notifications.value.length === 0) return
  try {
    const unreadIds = notifications.value.filter(n => !n.isRead).map(n => n.id)
    for (const id of unreadIds) {
      await markRead(id)
    }
    notifications.value.forEach(n => { n.isRead = true })
    appStore.setUnreadCount(0)
    showToast('已全部标记为已读')
  } catch {
    // silent fail
  }
}

function getTypeIcon(type: string): string {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: 'todo-list-o',
    SCHEDULE_COMPLETED: 'checked',
    SCHEDULE_OVERDUE: 'warning-o',
    REQUEST_CREATED: 'comment-o',
    REQUEST_APPROVED: 'passed',
    REQUEST_REJECTED: 'close',
    MEMBER_JOINED: 'friends-o',
    ROOM_ACTIVATED: 'smile-o',
    ITEM_SUBMITTED: 'flag-o',
    ITEM_APPROVED: 'passed',
    ITEM_REJECTED: 'close',
    VOTE_REQUIRED: 'bullhorn-o',
    CONFIG_CHANGED: 'setting-o',
  }
  return map[type] || 'info-o'
}

function getTypeColor(type: string): string {
  const map: Record<string, string> = {
    SCHEDULE_ASSIGNED: '#1989fa',
    SCHEDULE_COMPLETED: '#07c160',
    SCHEDULE_OVERDUE: '#ee0a24',
    REQUEST_CREATED: '#ff976a',
    REQUEST_APPROVED: '#07c160',
    REQUEST_REJECTED: '#ee0a24',
    MEMBER_JOINED: '#1989fa',
    ROOM_ACTIVATED: '#07c160',
    ITEM_SUBMITTED: '#ff976a',
    ITEM_APPROVED: '#07c160',
    ITEM_REJECTED: '#ee0a24',
    VOTE_REQUIRED: '#f5a623',
    CONFIG_CHANGED: '#7232dd',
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
.notifications-page {
  min-height: 100vh;
  background: var(--van-background-2);
}

.mark-all-btn {
  font-size: 14px;
  color: var(--van-primary-color);
}

.notification-title {
  display: flex;
  align-items: center;
  font-size: 14px;
}

.unread-title {
  font-weight: 600;
}

.notification-label {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin-top: 4px;
}

.notification-content {
  font-size: 12px;
  color: var(--van-gray-6);
  overflow: hidden;
  text-overflow: ellipsis;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
}

.notification-time {
  font-size: 11px;
  color: var(--van-gray-4);
}
</style>
