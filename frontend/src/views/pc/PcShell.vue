<template>
  <el-container class="pc-shell">
    <!-- Sidebar -->
    <el-aside :width="isCollapsed ? '64px' : '240px'" class="pc-sidebar">
      <div class="sidebar-header">
        <div class="logo-area" @click="$router.push('/pc/dashboard')">
          <el-icon :size="28" color="#409eff"><HomeFilled /></el-icon>
          <span v-show="!isCollapsed" class="logo-title">家庭卫生打扫记录系统</span>
        </div>
      </div>

      <el-menu
        :default-active="activeMenu"
        :collapse="isCollapsed"
        :router="true"
        background-color="#304156"
        text-color="#bfcbd9"
        active-text-color="#409eff"
        class="sidebar-menu"
      >
        <el-menu-item index="/pc/dashboard">
          <el-icon><HomeFilled /></el-icon>
          <template #title>首页</template>
        </el-menu-item>
        <el-menu-item index="/pc/schedule">
          <el-icon><List /></el-icon>
          <template #title>任务管理</template>
        </el-menu-item>
        <el-menu-item index="/pc/calendar">
          <el-icon><Calendar /></el-icon>
          <template #title>日历视图</template>
        </el-menu-item>
        <el-menu-item index="/pc/stats">
          <el-icon><DataAnalysis /></el-icon>
          <template #title>统计分析</template>
        </el-menu-item>
        <el-menu-item index="/pc/requests">
          <el-icon><Document /></el-icon>
          <template #title>申请管理</template>
        </el-menu-item>
        <el-menu-item index="/pc/notifications">
          <el-icon>
            <el-badge :value="appStore.unreadCount" :hidden="appStore.unreadCount === 0" :max="99">
              <Bell />
            </el-badge>
          </el-icon>
          <template #title>消息中心</template>
        </el-menu-item>
        <el-menu-item index="/pc/room-config">
          <el-icon><Setting /></el-icon>
          <template #title>房间配置</template>
        </el-menu-item>
      </el-menu>

      <!-- Bottom user area -->
      <div class="sidebar-footer">
        <div class="user-info" v-if="roomStore.isLoggedIn">
          <el-avatar :size="32" icon="UserFilled" />
          <div v-show="!isCollapsed" class="user-detail">
            <span class="user-name">{{ roomStore.displayName }}</span>
            <el-tag size="small" :type="roomStore.isCreator ? 'danger' : 'primary'">
              {{ roomStore.isCreator ? '创建者' : '成员' }}
            </el-tag>
          </div>
          <el-button
            v-show="!isCollapsed"
            text
            size="small"
            @click="handleLogout"
            class="logout-btn"
          >
            <el-icon><SwitchButton /></el-icon>
          </el-button>
        </div>
        <el-button
          v-else
          type="primary"
          size="small"
          @click="$router.push('/pc/join')"
          class="login-btn"
        >
          登录
        </el-button>
      </div>
    </el-aside>

    <!-- Main content -->
    <el-container class="pc-main-container">
      <el-header class="pc-header" height="56px">
        <div class="header-left">
          <el-button
            text
            @click="isCollapsed = !isCollapsed"
            class="collapse-btn"
          >
            <el-icon :size="20">
              <Expand v-if="isCollapsed" />
              <Fold v-else />
            </el-icon>
          </el-button>
          <el-breadcrumb separator="/">
            <el-breadcrumb-item :to="{ path: '/pc/dashboard' }">首页</el-breadcrumb-item>
            <el-breadcrumb-item v-if="pageTitle">{{ pageTitle }}</el-breadcrumb-item>
          </el-breadcrumb>
        </div>
        <div class="header-right">
          <el-tooltip content="刷新" placement="bottom">
            <el-button text circle @click="handleRefresh">
              <el-icon><Refresh /></el-icon>
            </el-button>
          </el-tooltip>
        </div>
      </el-header>

      <el-main class="pc-main">
        <router-view v-slot="{ Component }">
          <transition name="fade" mode="out-in">
            <component :is="Component" />
          </transition>
        </router-view>
      </el-main>
    </el-container>
  </el-container>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useRoomStore } from '@/stores/room'
import { useAppStore } from '@/stores/app'
import { ElMessageBox } from 'element-plus'
import {
  HomeFilled, List, Calendar, DataAnalysis, Document,
  Bell, Setting, UserFilled, Expand, Fold, Refresh, SwitchButton
} from '@element-plus/icons-vue'

const route = useRoute()
const router = useRouter()
const roomStore = useRoomStore()
const appStore = useAppStore()

const isCollapsed = ref(false)

const activeMenu = computed(() => {
  const path = route.path
  if (path.startsWith('/pc/dashboard')) return '/pc/dashboard'
  if (path.startsWith('/pc/schedule')) return '/pc/schedule'
  if (path.startsWith('/pc/calendar')) return '/pc/calendar'
  if (path.startsWith('/pc/stats')) return '/pc/stats'
  if (path.startsWith('/pc/requests')) return '/pc/requests'
  if (path.startsWith('/pc/notifications')) return '/pc/notifications'
  if (path.startsWith('/pc/room-config')) return '/pc/room-config'
  return path
})

const pageTitle = computed(() => {
  const metaTitle = route.meta?.title as string
  return metaTitle || ''
})

function handleLogout() {
  ElMessageBox.confirm('确定要退出登录吗？', '提示', {
    confirmButtonText: '确定',
    cancelButtonText: '取消',
    type: 'warning'
  }).then(() => {
    roomStore.clearAuth()
    router.push('/pc/join')
  }).catch(() => {})
}

function handleRefresh() {
  window.location.reload()
}
</script>

<style scoped>
.pc-shell {
  height: 100vh;
  overflow: hidden;
}

.pc-sidebar {
  background-color: #304156;
  display: flex;
  flex-direction: column;
  transition: width 0.3s ease;
  overflow: hidden;
}

.sidebar-header {
  height: 56px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.logo-area {
  display: flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
  padding: 0 16px;
}

.logo-title {
  font-size: 16px;
  font-weight: 600;
  color: #fff;
  white-space: nowrap;
}

.sidebar-menu {
  flex: 1;
  border-right: none;
  overflow-y: auto;
}

.sidebar-menu:not(.el-menu--collapse) {
  width: 240px;
}

.sidebar-footer {
  padding: 12px;
  border-top: 1px solid rgba(255, 255, 255, 0.1);
}

.user-info {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #bfcbd9;
}

.user-detail {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.user-name {
  font-size: 13px;
  color: #e0e0e0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.logout-btn {
  color: #bfcbd9;
}

.logout-btn:hover {
  color: #f56c6c;
}

.login-btn {
  width: 100%;
}

.pc-main-container {
  flex-direction: column;
  overflow: hidden;
}

.pc-header {
  background: #fff;
  border-bottom: 1px solid #e4e7ed;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 20px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.05);
}

.header-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.collapse-btn {
  font-size: 20px;
  color: #606266;
}

.pc-main {
  background: #f0f2f5;
  padding: 20px;
  overflow-y: auto;
  flex: 1;
}

.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.2s ease;
}

.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>
