import api from './api'
import type {
  DashboardSummary,
  LowStockItem,
  StockValueReport,
} from '../types/reports'

export async function getSummary(
  fromUtc: string,
  toUtc: string,
): Promise<DashboardSummary> {
  const { data } = await api.get<DashboardSummary>('/api/reports/summary', {
    params: { fromUtc, toUtc },
  })

  return data
}

export async function getLowStock(take = 10): Promise<LowStockItem[]> {
  const { data } = await api.get<LowStockItem[]>('/api/reports/low-stock', {
    params: { take },
  })

  return data
}

export async function getStockValue(): Promise<StockValueReport> {
  const { data } = await api.get<StockValueReport>('/api/reports/stock-value')

  return data
}
