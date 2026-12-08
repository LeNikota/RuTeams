import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { authApi } from '@/api/endpoints/auth'
import { toApiError } from '@/api/errors'
import { clearSession, getStoredSession, isExpired, saveSession } from '@/auth/session'
import type { UserDto } from '@/types/auth'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous' | 'error'

export interface AuthContextValue {
  status: AuthStatus
  user: UserDto | null
  login: (email: string, password: string) => Promise<void>
  register: (email: string, displayName: string, password: string) => Promise<void>
  logout: () => void
  retry: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

const UNAUTHORIZED_EVENT = 'ruteams:unauthorized'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [status, setStatus] = useState<AuthStatus>('loading')
  const [user, setUser] = useState<UserDto | null>(null)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    let cancelled = false

    async function boot() {
      const session = getStoredSession()
      if (!session || isExpired(session)) {
        clearSession()
        if (cancelled) return
        setUser(null)
        setStatus('anonymous')
        return
      }

      if (!cancelled) setStatus('loading')
      try {
        const me = await authApi.me()
        if (cancelled) return
        setUser(me)
        setStatus('authenticated')
      } catch (error) {
        if (cancelled) return
        if (toApiError(error).status === 401) {
          clearSession()
          queryClient.clear()
          setUser(null)
          setStatus('anonymous')
          return
        }
        setUser(null)
        setStatus('error')
      }
    }

    void boot()

    return () => {
      cancelled = true
    }
  }, [attempt, queryClient])

  useEffect(() => {
    function handleUnauthorized() {
      clearSession()
      queryClient.clear()
      setUser(null)
      setStatus('anonymous')
    }

    window.addEventListener(UNAUTHORIZED_EVENT, handleUnauthorized)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, handleUnauthorized)
  }, [queryClient])

  const login = useCallback(
    async (email: string, password: string) => {
      const response = await authApi.login({ email, password })
      saveSession(response)
      queryClient.clear()
      setUser(response.user)
      setStatus('authenticated')
    },
    [queryClient],
  )

  const register = useCallback(
    async (email: string, displayName: string, password: string) => {
      const response = await authApi.register({ email, displayName, password })
      saveSession(response)
      queryClient.clear()
      setUser(response.user)
      setStatus('authenticated')
    },
    [queryClient],
  )

  const logout = useCallback(() => {
    clearSession()
    queryClient.clear()
    setUser(null)
    setStatus('anonymous')
  }, [queryClient])

  const retry = useCallback(() => {
    setStatus('loading')
    setAttempt((value) => value + 1)
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({ status, user, login, register, logout, retry }),
    [status, user, login, register, logout, retry],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used within AuthProvider')
  return context
}