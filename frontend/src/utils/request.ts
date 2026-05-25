import axios, { type AxiosInstance, type AxiosRequestConfig } from 'axios'
import type { ApiResponse } from '@/types/api'
import { getToken, clearToken } from './storage'

const http: AxiosInstance = axios.create({
  baseURL: '/api',
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
})

// Request interceptor
http.interceptors.request.use(
  (config) => {
    const token = getToken()
    if (token) {
      config.headers.Authorization = `Bearer ${token.roomCode}:${token.userToken}`
    }
    return config
  },
  (error) => {
    return Promise.reject(error)
  }
)

// Response interceptor
http.interceptors.response.use(
  (response) => {
    const data = response.data as ApiResponse

    if (!data.success) {
      // Error handling — use alert for simplicity; can be replaced with UI toast later
      console.error(`[API Error] ${data.message}`)

      // Check if current user agent is mobile or PC for appropriate error display
      const isMobile = /Mobile|Android|iPhone/i.test(navigator.userAgent)
      if (isMobile) {
        // Vant Toast would go here once integrated
        alert(data.message || '请求失败')
      } else {
        // Element Plus ElMessage would go here once integrated
        alert(data.message || '请求失败')
      }

      return Promise.reject(new Error(data.message || '请求失败'))
    }

    return response
  },
  (error) => {
    console.error(`[HTTP Error] ${error.message}`)

    if (error.response?.status === 401) {
      clearToken()
      // Redirect to join page
      const isMobile = /Mobile|Android|iPhone/i.test(navigator.userAgent)
      if (isMobile) {
        window.location.href = '/m/join'
      } else {
        window.location.href = '/pc/join'
      }
    } else {
      alert(error.message || '网络错误')
    }

    return Promise.reject(error)
  }
)

// Typed helper functions
export async function get<T = any>(url: string, params?: Record<string, any>): Promise<ApiResponse<T>> {
  const config: AxiosRequestConfig = { params }
  const response = await http.get<ApiResponse<T>>(url, config)
  return response.data
}

export async function post<T = any>(url: string, data?: any): Promise<ApiResponse<T>> {
  const response = await http.post<ApiResponse<T>>(url, data)
  return response.data
}

export async function put<T = any>(url: string, data?: any): Promise<ApiResponse<T>> {
  const response = await http.put<ApiResponse<T>>(url, data)
  return response.data
}

export async function del<T = any>(url: string): Promise<ApiResponse<T>> {
  const response = await http.delete<ApiResponse<T>>(url)
  return response.data
}

export default http
