import { createApp } from 'vue'
import App from './App.vue'
import router from './router'
import pinia from './stores'
import { getToken } from './utils/storage'

// Import Vant styles
import 'vant/lib/index.css'

// Import Element Plus styles
import 'element-plus/dist/index.css'

const app = createApp(App)

app.use(pinia)
app.use(router)

app.mount('#app')

// Detect user agent and redirect to appropriate interface
const token = getToken()
const currentPath = window.location.pathname

// Only redirect from root path
if (currentPath === '/' || currentPath === '') {
  const isMobile = /Mobile|Android|iPhone/i.test(navigator.userAgent)
  if (isMobile) {
    router.replace('/m/')
  } else {
    router.replace('/pc/')
  }
}
