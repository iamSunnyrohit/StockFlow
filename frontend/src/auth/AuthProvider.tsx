import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { AuthContext } from './authContext'
import type { AuthContextValue } from './authContext'
import * as authService from '../services/authService'
import {
  UNAUTHORIZED_EVENT,
  clearSession,
  readSession,
  writeSession,
} from '../services/tokenStorage'
import type { StoredSession } from '../services/tokenStorage'
import type { Role } from '../types/auth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()

  // Restored synchronously so a refresh does not flash the login page.
  const [session, setSession] = useState<StoredSession | null>(() =>
    readSession(),
  )

  const endSession = useCallback(() => {
    clearSession()
    setSession(null)
    // Never show one user's cached data to the next person who signs in.
    queryClient.clear()
  }, [queryClient])

  const login = useCallback(async (email: string, password: string) => {
    const response = await authService.login(email, password)

    const next: StoredSession = {
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      user: response.user,
    }

    writeSession(next)
    setSession(next)
  }, [])

  // The API client fires this when the server rejects our token.
  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, endSession)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, endSession)
  }, [endSession])

  // Sign out automatically when the token expires.
  const expiresAtUtc = session?.expiresAtUtc
  useEffect(() => {
    if (!expiresAtUtc) return

    const remaining = Math.max(Date.parse(expiresAtUtc) - Date.now(), 0)
    const timer = window.setTimeout(endSession, remaining)

    return () => window.clearTimeout(timer)
  }, [expiresAtUtc, endSession])

  const user = session?.user ?? null

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: user !== null,
      login,
      logout: endSession,
      hasRole: (...roles: Role[]) =>
        user !== null && user.roles.some((role) => roles.includes(role)),
    }),
    [user, login, endSession],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
