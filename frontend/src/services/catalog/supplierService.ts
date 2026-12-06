import api from '../api'

import type { PagedResult } from '../../types/catalog/common'

import type {
  Supplier,
  SupplierQueryParams,
  CreateSupplierRequest,
  UpdateSupplierRequest,
} from '../../types/catalog/supplier'

const BASE_URL = '/api/suppliers'

export const supplierService = {
  async getAll(
    params: SupplierQueryParams = {},
  ): Promise<PagedResult<Supplier>> {
    const response = await api.get<PagedResult<Supplier>>(
      BASE_URL,
      { params },
    )

    return response.data
  },

  async getById(id: string): Promise<Supplier> {
    const response = await api.get<Supplier>(
      `${BASE_URL}/${id}`,
    )

    return response.data
  },

  async create(
    request: CreateSupplierRequest,
  ): Promise<Supplier> {
    const response = await api.post<Supplier>(
      BASE_URL,
      request,
    )

    return response.data
  },

  async update(
    id: string,
    request: UpdateSupplierRequest,
  ): Promise<Supplier> {
    const response = await api.put<Supplier>(
      `${BASE_URL}/${id}`,
      request,
    )

    return response.data
  },

  async deactivate(id: string): Promise<void> {
    await api.patch(`${BASE_URL}/${id}/deactivate`)
  },
}
