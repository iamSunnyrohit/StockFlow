import type { PaginationParams } from './common'

export interface Supplier {
  id: string
  name: string
  contactPerson: string | null
  email: string | null
  phone: string | null
  address: string | null
  city: string | null
  isActive: boolean
  createdAtUtc: string
}

export interface CreateSupplierRequest {
  name: string
  contactPerson?: string | null
  email?: string | null
  phone?: string | null
  address?: string | null
  city?: string | null
}

export interface UpdateSupplierRequest {
  name: string
  contactPerson?: string | null
  email?: string | null
  phone?: string | null
  address?: string | null
  city?: string | null
}

export interface SupplierQueryParams extends PaginationParams {}
