<template>
  <div class="mobile-shell">
    <van-nav-bar title="家庭卫生打扫" fixed placeholder>
      <template #right>
        <van-icon name="setting-o" size="20" @click="$router.push('/m/room-config')" />
      </template>
    </van-nav-bar>
    <div class="shell-content">
      <router-view v-slot="{ Component }">
        <keep-alive :include="['MobileDashboard', 'MobileSchedule', 'MobileCalendar', 'MobileStats']">
          <component :is="Component" />
        </keep-alive>
      </router-view>
    </div>
    <van-tabbar v-model="activeTab" route fixed placeholder safe-area-inset-bottom>
      <van-tabbar-item icon="home-o" to="/m/dashboard">首页</van-tabbar-item>
      <van-tabbar-item icon="todo-list-o" to="/m/schedule">任务</van-tabbar-item>
      <van-tabbar-item icon="calendar-o" to="/m/calendar">日历</van-tabbar-item>
      <van-tabbar-item icon="envelope-o" to="/m/notifications" :badge="unreadBadge">消息</van-tabbar-item>
      <van-tabbar-item icon="user-o" to="/m/stats">我的</van-tabbar-item>
    </van-tabbar>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { useAppStore } from '@/stores/app'

const route = useRoute()
const appStore = useAppStore()

const activeTab = computed(() => {
  const path = route.path
  if (path.startsWith('/m/dashboard')) return 0
  if (path.startsWith('/m/schedule')) return 1
  if (path.startsWith('/m/calendar')) return 2
  if (path.startsWith('/m/notifications')) return 3
  if (path.startsWith('/m/stats')) return 4
  return 0
})

const unreadBadge = computed(() => {
  const count = appStore.unreadCount
  if (count <= 0) return ''
  return count > 99 ? '99+' : String(count)
})
</script>

<style scoped>
.mobile-shell {
  min-height: 100vh;
  background: var(--van-background-2);
}

.shell-content {
  min-height: calc(100vh - 96px);
}
</style>
