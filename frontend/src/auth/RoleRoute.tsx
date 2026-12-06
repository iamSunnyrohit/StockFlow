import { Outlet } from 'react-router-dom'
import { useAuth } from './useAuth'
import ForbiddenPage from '../pages/ForbiddenPage'
import type { Role } from '../types/auth'

export default function RoleRoute({ roles }: { roles: Role[] }) {
  const { hasRole } = useAuth()

  return hasRole(...roles) ? <Outlet /> : <ForbiddenPage />
}
