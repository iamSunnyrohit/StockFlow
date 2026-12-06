import type { LowStockItem } from '../types/reports'
import { formatNumber } from '../services/format'

export default function LowStockTable({ items }: { items: LowStockItem[] }) {
  if (items.length === 0) {
    return (
      <p className="text-sm text-slate-500">
        Nothing is below its reorder level. Items only appear here once a
        reorder level above zero is set.
      </p>
    )
  }

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead className="text-xs uppercase tracking-wide text-slate-500">
          <tr>
            <th className="pb-2 pr-4 font-medium">Product</th>
            <th className="pb-2 pr-4 font-medium">Warehouse</th>
            <th className="pb-2 pr-4 text-right font-medium">On hand</th>
            <th className="pb-2 pr-4 text-right font-medium">Reorder at</th>
            <th className="pb-2 text-right font-medium">Short by</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-800">
          {items.map((item) => (
            <tr key={item.inventoryId}>
              <td className="py-2 pr-4">
                <p className="font-medium text-slate-200">{item.productName}</p>
                <p className="text-xs text-slate-500">{item.productSku}</p>
              </td>
              <td className="py-2 pr-4 text-slate-400">{item.warehouseCode}</td>
              <td className="py-2 pr-4 text-right tabular-nums">
                {formatNumber(item.quantityOnHand)}
              </td>
              <td className="py-2 pr-4 text-right tabular-nums text-slate-400">
                {formatNumber(item.reorderLevel)}
              </td>
              <td className="py-2 text-right font-semibold tabular-nums text-amber-300">
                {formatNumber(item.shortage)}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
