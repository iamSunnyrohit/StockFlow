import api from './api'
import type { LoginResponse } from '../types/auth'

export async function login(
  email: string,
  password: string,
): Promise<LoginResponse> {
  const { data } = await api.post<LoginResponse>('/api/auth/login', {
    email,
    password,
  })

  return data
}
