import { createContext } from 'react'
import type { Role, UserDto } from '../types/auth'

export interface AuthContextValue {
  user: UserDto | null
  isAuthenticated: boolean
  login: (email: string, password: string) => Promise<void>
  logout: () => void
  hasRole: (...roles: Role[]) => boolean
}

export const AuthContext = createContext<AuthContextValue | null>(null)
