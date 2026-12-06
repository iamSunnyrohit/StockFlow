import { useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  AlertTriangle,
  Boxes,
  ClipboardList,
  PackageCheck,
  ShoppingCart,
  Truck,
  Wallet,
  Warehouse,
} from 'lucide-react'
import { useAuth } from '../auth/useAuth'
import LowStockTable from '../components/LowStockTable'
import StatCard from '../components/StatCard'
import StockValueChart from '../components/StockValueChart'
import { getErrorMessage } from '../services/errors'
import { formatCurrency, formatNumber } from '../services/format'
import * as reportService from '../services/reportService'

const RANGES = [
  { label: '7 days', days: 7 },
  { label: '30 days', days: 30 },
  { label: '90 days', days: 90 },
  { label: '1 year', days: 365 },
] as const

export default function DashboardPage() {
  const { user } = useAuth()
  const [days, setDays] = useState<number>(30)

  // The range end is rounded to the minute so the query key stays stable
  // between renders instead of changing every millisecond.
  const range = useMemo(() => {
    const to = new Date()
    to.setSeconds(0, 0)
    const from = new Date(to.getTime() - days * 24 * 60 * 60 * 1000)

    return { from: from.toISOString(), to: to.toISOString() }
  }, [days])

  const summary = useQuery({
    queryKey: ['reports', 'summary', range.from, range.to],
    queryFn: () => reportService.getSummary(range.from, range.to),
  })

  const lowStock = useQuery({
    queryKey: ['reports', 'low-stock'],
    queryFn: () => reportService.getLowStock(10),
  })

  const stockValue = useQuery({
    queryKey: ['reports', 'stock-value'],
    queryFn: reportService.getStockValue,
  })

  const data = summary.data
  const periodLabel = RANGES.find((r) => r.days === days)?.label ?? `${days} days`

  return (
    <div className="mx-auto max-w-6xl space-y-8">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <p className="text-sm font-semibold tracking-widest text-blue-400">
            STOCKFLOW / DASHBOARD
          </p>
          <h1 className="mt-2 text-3xl font-bold">
            Welcome, {user?.fullName.split(' ')[0]}
          </h1>
        </div>

        <div
          role="group"
          aria-label="Reporting period"
          className="flex rounded-lg border border-slate-700 bg-slate-900 p-1"
        >
          {RANGES.map((option) => (
            <button
              key={option.days}
              type="button"
              onClick={() => setDays(option.days)}
              aria-pressed={days === option.days}
              className={`rounded-md px-3 py-1 text-sm transition-colors ${
                days === option.days
                  ? 'bg-blue-600 text-white'
                  : 'text-slate-400 hover:text-slate-100'
              }`}
            >
              {option.label}
            </button>
          ))}
        </div>
      </div>

      {summary.isError && (
        <div
          role="alert"
          className="flex items-center justify-between rounded-lg border border-red-500/30 bg-red-500/10 px-4 py-3 text-sm text-red-300"
        >
          <span>{getErrorMessage(summary.error)}</span>
          <button
            type="button"
            onClick={() => void summary.refetch()}
            className="font-medium underline"
          >
            Retry
          </button>
        </div>
      )}

      <section aria-label="Key figures" className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {data ? (
          <>
            <StatCard
              label="Stock value (at cost)"
              value={formatCurrency(data.totalStockValueAtCost)}
              hint={`${data.activeWarehouses} active warehouses`}
              icon={Wallet}
            />
            <StatCard
              label="Low-stock items"
              value={formatNumber(data.lowStockCount)}
              hint="At or below reorder level"
              icon={AlertTriangle}
              tone={data.lowStockCount > 0 ? 'warning' : 'default'}
            />
            <StatCard
              label={`Sales · ${periodLabel}`}
              value={formatCurrency(data.sales.totalAmount)}
              hint={`${data.sales.orderCount} completed orders`}
              icon={ShoppingCart}
            />
            <StatCard
              label={`Purchases · ${periodLabel}`}
              value={formatCurrency(data.purchases.totalAmount)}
              hint={`${data.purchases.orderCount} received orders`}
              icon={Truck}
            />
            <StatCard
              label="Open sales orders"
              value={formatNumber(data.openSalesOrders)}
              hint="Not yet completed or cancelled"
              icon={ClipboardList}
            />
            <StatCard
              label="Open purchase orders"
              value={formatNumber(data.openPurchaseOrders)}
              hint="Not yet received or cancelled"
              icon={PackageCheck}
            />
            <StatCard
              label="Active products"
              value={formatNumber(data.activeProducts)}
              icon={Boxes}
            />
            <StatCard
              label="Active suppliers"
              value={formatNumber(data.activeSuppliers)}
              icon={Warehouse}
            />
          </>
        ) : (
          Array.from({ length: 8 }, (_, index) => (
            <div
              key={index}
              className="h-28 animate-pulse rounded-xl border border-slate-800 bg-slate-900"
            />
          ))
        )}
      </section>

      <section className="grid gap-5 lg:grid-cols-2">
        <div className="rounded-xl border border-slate-800 bg-slate-900 p-6">
          <h2 className="mb-1 text-lg font-semibold">Stock value by warehouse</h2>
          <p className="mb-4 text-xs text-slate-500">Quantity × unit cost</p>

          {stockValue.isPending ? (
            <p className="text-sm text-slate-400">Loading…</p>
          ) : stockValue.isError ? (
            <p className="text-sm text-red-400">{getErrorMessage(stockValue.error)}</p>
          ) : (
            <StockValueChart data={stockValue.data.warehouses} />
          )}
        </div>

        <div className="rounded-xl border border-slate-800 bg-slate-900 p-6">
          <h2 className="mb-1 text-lg font-semibold">Low stock</h2>
          <p className="mb-4 text-xs text-slate-500">Biggest shortages first</p>

          {lowStock.isPending ? (
            <p className="text-sm text-slate-400">Loading…</p>
          ) : lowStock.isError ? (
            <p className="text-sm text-red-400">{getErrorMessage(lowStock.error)}</p>
          ) : (
            <LowStockTable items={lowStock.data} />
          )}
        </div>
      </section>
    </div>
  )
}
