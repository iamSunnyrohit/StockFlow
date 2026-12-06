export const ROLES = ['Admin', 'Manager', 'Viewer'] as const

export type Role = (typeof ROLES)[number]

export interface UserDto {
  id: string
  email: string
  fullName: string
  roles: Role[]
  isActive: boolean
  createdAtUtc: string
}

export interface LoginResponse {
  accessToken: string
  tokenType: string
  expiresAtUtc: string
  user: UserDto
}
