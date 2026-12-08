import type { AuthResponse } from '@/types/auth'

export const STORAGE_KEY = 'ruteams.session'

export interface StoredSession {
  token: string
  expiresAtUtc: string
}

export function getStoredSession(): StoredSession | null {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) return null
  try {
    const parsed: unknown = JSON.parse(raw)
    if (
      typeof parsed === 'object' &&
      parsed !== null &&
      typeof (parsed as StoredSession).token === 'string' &&
      typeof (parsed as StoredSession).expiresAtUtc === 'string'
    ) {
      return { token: (parsed as StoredSession).token, expiresAtUtc: (parsed as StoredSession).expiresAtUtc }
    }
    return null
  } catch {
    return null
  }
}

export function saveSession(response: AuthResponse): void {
  const session: StoredSession = {
    token: response.token,
    expiresAtUtc: response.expiresAtUtc,
  }
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

export function clearSession(): void {
  localStorage.removeItem(STORAGE_KEY)
}

export function isExpired(session: StoredSession | null): boolean {
  if (!session) return true
  const expiresAt = new Date(session.expiresAtUtc).getTime()
  if (Number.isNaN(expiresAt)) return true
  return expiresAt <= Date.now()
}