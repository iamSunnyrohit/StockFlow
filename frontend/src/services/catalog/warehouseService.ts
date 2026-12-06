import api from '../api'

import type {
  Warehouse,
  CreateWarehouseRequest,
  UpdateWarehouseRequest,
} from '../../types/catalog/warehouse'

const BASE_URL = '/api/warehouses'

export const warehouseService = {
  async getAll(): Promise<Warehouse[]> {
    const response = await api.get<Warehouse[]>(BASE_URL)

    return response.data
  },

  async getById(id: string): Promise<Warehouse> {
    const response = await api.get<Warehouse>(
      `${BASE_URL}/${id}`,
    )

    return response.data
  },

  async create(
    request: CreateWarehouseRequest,
  ): Promise<Warehouse> {
    const response = await api.post<Warehouse>(
      BASE_URL,
      request,
    )

    return response.data
  },

  async update(
    id: string,
    request: UpdateWarehouseRequest,
  ): Promise<Warehouse> {
    const response = await api.put<Warehouse>(
      `${BASE_URL}/${id}`,
      request,
    )

    return response.data
  },

  async deactivate(id: string): Promise<void> {
    await api.patch(`${BASE_URL}/${id}/deactivate`)
  },
}
