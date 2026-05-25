import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { useRoomStore } from '@/stores/room'

const isMobileUA = (): boolean => /Mobi|Android|iPhone/i.test(navigator.userAgent)

const MobileShell = () => import('@/views/m/MobileShell.vue')
const PcShell = () => import('@/views/pc/PcShell.vue')

const JoinRoomMobile = () => import('@/views/m/JoinRoom.vue')
const SetupRoomMobile = () => import('@/views/m/SetupRoom.vue')
const DashboardMobile = () => import('@/views/m/Dashboard.vue')
const TodayScheduleMobile = () => import('@/views/m/TodaySchedule.vue')
const CalendarMobile = () => import('@/views/m/Calendar.vue')
const RequestsMobile = () => import('@/views/m/Requests.vue')
const NotificationsMobile = () => import('@/views/m/Notifications.vue')
const StatisticsMobile = () => import('@/views/m/Stats.vue')
const RoomConfigMobile = () => import('@/views/m/RoomConfig.vue')
const VacationPauseMobile = () => import('@/views/m/VacationPause.vue')

const JoinRoomPc = () => import('@/views/pc/JoinRoom.vue')
const SetupRoomPc = () => import('@/views/pc/SetupRoom.vue')
const DashboardPc = () => import('@/views/pc/Dashboard.vue')
const CalendarPc = () => import('@/views/pc/Calendar.vue')
const StatsPc = () => import('@/views/pc/Stats.vue')
const RequestsPc = () => import('@/views/pc/Requests.vue')
const NotificationsPc = () => import('@/views/pc/Notifications.vue')
const RoomConfigPc = () => import('@/views/pc/RoomConfig.vue')

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    redirect: () => (isMobileUA() ? '/m' : '/pc'),
  },
  {
    path: '/m',
    component: MobileShell,
    children: [
      { path: '', redirect: '/m/dashboard' },
      { path: 'join', name: 'MobileJoin', component: JoinRoomMobile },
      { path: 'setup', name: 'MobileSetup', component: SetupRoomMobile },
      { path: 'dashboard', name: 'MobileDashboard', component: DashboardMobile },
      { path: 'schedule', name: 'MobileSchedule', component: TodayScheduleMobile },
      { path: 'calendar', name: 'MobileCalendar', component: CalendarMobile },
      { path: 'requests', name: 'MobileRequests', component: RequestsMobile },
      { path: 'notifications', name: 'MobileNotifications', component: NotificationsMobile },
      { path: 'stats', name: 'MobileStats', component: StatisticsMobile },
      { path: 'room-config', name: 'MobileRoomConfig', component: RoomConfigMobile },
      { path: 'vacation-pause', name: 'MobileVacationPause', component: VacationPauseMobile },
    ],
  },
  {
    path: '/pc',
    component: PcShell,
    children: [
      { path: '', redirect: '/pc/dashboard' },
      { path: 'join', name: 'PcJoin', component: JoinRoomPc },
      { path: 'setup', name: 'PcSetup', component: SetupRoomPc },
      { path: 'dashboard', name: 'PcDashboard', component: DashboardPc },
      { path: 'calendar', name: 'PcCalendar', component: CalendarPc },
      { path: 'stats', name: 'PcStats', component: StatsPc },
      { path: 'requests', name: 'PcRequests', component: RequestsPc },
      { path: 'notifications', name: 'PcNotifications', component: NotificationsPc },
      { path: 'room-config', name: 'PcRoomConfig', component: RoomConfigPc },
    ],
  },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

const AUTH_FREE_ROUTES = [
  'MobileJoin',
  'PcJoin',
]

router.beforeEach((to, _from, next) => {
  if (AUTH_FREE_ROUTES.includes(to.name as string)) {
    next()
    return
  }

  const roomStore = useRoomStore()
  if (!roomStore.roomCode) {
    if (to.path.startsWith('/pc')) {
      next({ name: 'PcJoin' })
    } else {
      next({ name: 'MobileJoin' })
    }
    return
  }

  next()
})

export default router
