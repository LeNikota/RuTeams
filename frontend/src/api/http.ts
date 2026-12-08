import axios from 'axios'
import type { AxiosRequestConfig } from 'axios'
import { clearSession, getStoredSession, isExpired } from '@/auth/session'

export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? '',
})

http.interceptors.request.use((config) => {
  const session = getStoredSession()
  if (session && isExpired(session)) {
    clearSession()
  } else if (session) {
    config.headers.set('Authorization', `Bearer ${session.token}`)
  }
  return config
})

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (axios.isAxiosError(error) && error.response?.status === 401) {
      window.dispatchEvent(new Event('ruteams:unauthorized'))
    }
    return Promise.reject(error)
  },
)

export async function request<T>(config: AxiosRequestConfig): Promise<T> {
  const response = await http.request<T>(config)
  return response.data
}