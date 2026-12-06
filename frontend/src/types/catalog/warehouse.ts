
export interface Warehouse {
    id: string
    name: string
    code: string
    address: string | null
    city: string | null
    isActive: boolean
    createdAtUtc: string
  }
  
  export interface CreateWarehouseRequest {
    name: string
    code: string
    address?: string | null
    city?: string | null
  }
  
  export interface UpdateWarehouseRequest {
    name: string
    address?: string | null
    city?: string | null
  }
  