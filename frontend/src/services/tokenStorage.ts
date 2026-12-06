import type { UserDto } from '../types/auth'

const KEY = 'stockflow.session'

// Fired by the API client when the server rejects the current token,
// so the AuthProvider can sign the user out without a page reload.
export const UNAUTHORIZED_EVENT = 'stockflow:unauthorized'

export interface StoredSession {
  accessToken: string
  expiresAtUtc: string
  user: UserDto
}

export function readSession(): StoredSession | null {
  try {
    const raw = sessionStorage.getItem(KEY)
    if (!raw) return null

    const session = JSON.parse(raw) as Partial<StoredSession>

    if (!session.accessToken || !session.user || !session.expiresAtUtc) {
      return null
    }

    if (Date.parse(session.expiresAtUtc) <= Date.now()) {
      clearSession()
      return null
    }

    return session as StoredSession
  } catch {
    return null
  }
}

export function writeSession(session: StoredSession): void {
  try {
    sessionStorage.setItem(KEY, JSON.stringify(session))
  } catch {
    // Storage can be unavailable (private mode, quota). The in-memory
    // session still works for this page load.
  }
}

export function clearSession(): void {
  try {
    sessionStorage.removeItem(KEY)
  } catch {
    // Nothing to do.
  }
}
