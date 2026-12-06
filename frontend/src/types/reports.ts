export interface OrderTotals {
  orderCount: number
  subtotal: number
  taxAmount: number
  totalAmount: number
}

export interface DashboardSummary {
  fromUtc: string
  toUtc: string
  activeProducts: number
  activeWarehouses: number
  activeSuppliers: number
  lowStockCount: number
  totalStockValueAtCost: number
  purchases: OrderTotals
  sales: OrderTotals
  openPurchaseOrders: number
  openSalesOrders: number
}

export interface LowStockItem {
  inventoryId: string
  productId: string
  productSku: string
  productName: string
  warehouseId: string
  warehouseCode: string
  warehouseName: string
  quantityOnHand: number
  reorderLevel: number
  shortage: number
}

export interface WarehouseStockValue {
  warehouseId: string
  warehouseCode: string
  warehouseName: string
  productCount: number
  totalQuantity: number
  stockValueAtCost: number
}

export interface StockValueReport {
  warehouses: WarehouseStockValue[]
  totalQuantity: number
  totalStockValueAtCost: number
}
