export interface Product {
    id: string
    sku: string
    name: string
    description: string | null
    categoryId: string
    categoryName: string
    unitPrice: number
    unitCost: number
    isActive: boolean
    createdAtUtc: string
  }
  
  export interface CreateProductRequest {
    sku: string
    name: string
    description?: string | null
    categoryId: string
    unitPrice: number
    unitCost: number
  }
  
  export interface UpdateProductRequest {
    name: string
    description?: string | null
    categoryId: string
    unitPrice: number
    unitCost: number
  }
  
  export interface ProductQueryParams {
    page?: number
    pageSize?: number
    search?: string
    categoryId?: string
    isActive?: boolean
  }
  