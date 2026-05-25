import { defineStore } from 'pinia'
import { ref } from 'vue'

export const useAppStore = defineStore('app', () => {
  const isMobile = ref(/Mobi|Android|iPhone/i.test(navigator.userAgent))
  const currentRoute = ref('')
  const loading = ref(false)
  const unreadCount = ref(0)

  function setMobile(val: boolean) {
    isMobile.value = val
  }

  function setLoading(val: boolean) {
    loading.value = val
  }

  function setUnreadCount(val: number) {
    unreadCount.value = val
  }

  return {
    isMobile,
    currentRoute,
    loading,
    unreadCount,
    setMobile,
    setLoading,
    setUnreadCount,
  }
})
