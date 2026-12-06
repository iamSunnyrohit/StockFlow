import {
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import type { WarehouseStockValue } from '../types/reports'
import { formatCurrency } from '../services/format'

export default function StockValueChart({
  data,
}: {
  data: WarehouseStockValue[]
}) {
  if (data.length === 0) {
    return <p className="text-sm text-slate-500">No stock recorded yet.</p>
  }

  return (
    <div className="h-64">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={data} margin={{ top: 8, right: 8, bottom: 0, left: 8 }}>
          <CartesianGrid strokeDasharray="3 3" stroke="#1e293b" />
          <XAxis
            dataKey="warehouseCode"
            stroke="#64748b"
            tick={{ fontSize: 12 }}
          />
          <YAxis
            stroke="#64748b"
            tick={{ fontSize: 12 }}
            tickFormatter={(value: number) =>
              value >= 100000
                ? `${(value / 100000).toFixed(1)}L`
                : value >= 1000
                  ? `${(value / 1000).toFixed(0)}k`
                  : String(value)
            }
          />
          <Tooltip
            cursor={{ fill: 'rgba(148, 163, 184, 0.08)' }}
            contentStyle={{
              background: '#0f172a',
              border: '1px solid #334155',
              borderRadius: 8,
              color: '#e2e8f0',
            }}
            formatter={(value) => formatCurrency(Number(value))}
            labelFormatter={(_, payload) =>
              payload?.[0]?.payload?.warehouseName ?? ''
            }
          />
          <Bar dataKey="stockValueAtCost" name="Stock value" fill="#3b82f6" radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
