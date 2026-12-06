import api from '../api'

import type { PagedResult } from '../../types/catalog/common'

import type {
  Product,
  ProductQueryParams,
  CreateProductRequest,
  UpdateProductRequest,
} from '../../types/catalog/product'

const BASE_URL = '/api/products'

export const productService = {
  async getAll(
    params: ProductQueryParams = {},
  ): Promise<PagedResult<Product>> {
    const response = await api.get<PagedResult<Product>>(
      BASE_URL,
      { params },
    )

    return response.data
  },

  async getById(id: string): Promise<Product> {
    const response = await api.get<Product>(
      `${BASE_URL}/${id}`,
    )

    return response.data
  },

  async create(
    request: CreateProductRequest,
  ): Promise<Product> {
    const response = await api.post<Product>(
      BASE_URL,
      request,
    )

    return response.data
  },

  async update(
    id: string,
    request: UpdateProductRequest,
  ): Promise<Product> {
    const response = await api.put<Product>(
      `${BASE_URL}/${id}`,
      request,
    )

    return response.data
  },

  async deactivate(id: string): Promise<void> {
    await api.patch(`${BASE_URL}/${id}/deactivate`)
  },
}
