import { LayoutDashboard, Users } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import type { Role } from '../types/auth'

export interface NavItem {
  to: string
  label: string
  icon: LucideIcon
  // Omit for "any signed-in user".
  roles?: Role[]
}

// Later milestones add their screens here.
export const navItems: NavItem[] = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/users', label: 'Users', icon: Users, roles: ['Admin'] },
]
