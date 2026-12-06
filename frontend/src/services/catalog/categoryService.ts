import api from '../api'

import type {
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest,
} from '../../types/catalog/category'

const BASE_URL = '/api/categories'

export const categoryService = {
  async getAll(): Promise<Category[]> {
    const response = await api.get<Category[]>(BASE_URL)

    return response.data
  },

  async getById(id: string): Promise<Category> {
    const response = await api.get<Category>(
      `${BASE_URL}/${id}`,
    )

    return response.data
  },

  async create(
    request: CreateCategoryRequest,
  ): Promise<Category> {
    const response = await api.post<Category>(
      BASE_URL,
      request,
    )

    return response.data
  },

  async update(
    id: string,
    request: UpdateCategoryRequest,
  ): Promise<Category> {
    const response = await api.put<Category>(
      `${BASE_URL}/${id}`,
      request,
    )

    return response.data
  },

  async deactivate(id: string): Promise<void> {
    await api.patch(`${BASE_URL}/${id}/deactivate`)
  },
}
