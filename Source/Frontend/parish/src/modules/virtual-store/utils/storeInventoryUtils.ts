import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StoreAdjustmentFormValues, StoreAdjustmentInput, StoreBulkAdjustmentFormValues, StoreBulkAdjustmentInput, StoreInventoryPrintState, StoreInventoryTab, StoreLowStockQuery, StoreMovementReportQuery,
  StoreReversalFormValues, StoreReversalInput, StoreStaffTab, StoreStockBalanceQuery, StoreStockBalanceRow, StoreStockInFormValues, StoreStockInInput, StoreStockItemOption, StoreStockMovementQuery,
  StoreStockOutFormValues, StoreStockOutInput,
} from '../types/VirtualStore.types'
import { STORE_MOVEMENT_TYPE, STORE_SOURCE, STORE_STOCK_OUT_REASON } from '../validators/VirtualStore.validator'

//#region Constants

/** The sub-tabs of the Inventory tab, in order. */
export const STORE_INVENTORY_TABS: readonly { key: StoreInventoryTab; id: string; label: string }[] = Object.freeze([
  { key: 'balance', id: 'tabStoreInventoryBalance', label: 'Stock Balance' },
  { key: 'stockIn', id: 'tabStoreInventoryStockIn', label: 'Stock In' },
  { key: 'stockOut', id: 'tabStoreInventoryStockOut', label: 'Stock Out' },
  { key: 'adjustments', id: 'tabStoreInventoryAdjustments', label: 'Adjustments' },
  { key: 'history', id: 'tabStoreInventoryHistory', label: 'Stock History' },
  { key: 'report', id: 'tabStoreInventoryReport', label: 'Movement Report' },
  { key: 'lowStock', id: 'tabStoreInventoryLowStock', label: 'Low Stock' },
])

/** The words of the movement types of the stock history. */
export const STORE_MOVEMENT_TYPE_LABEL: Record<number, string> = {
  [STORE_MOVEMENT_TYPE.opening]: 'Opening Stock',
  [STORE_MOVEMENT_TYPE.stockIn]: 'Stock In',
  [STORE_MOVEMENT_TYPE.stockOut]: 'Stock Out',
  [STORE_MOVEMENT_TYPE.adjustment]: 'Adjustment',
  [STORE_MOVEMENT_TYPE.reversal]: 'Reversal',
}

/** The movement types the history can be filtered by. */
export const STORE_MOVEMENT_TYPE_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  Object.entries(STORE_MOVEMENT_TYPE_LABEL).map(([value, label]) => ({ value, label })),
)

/** The sources of a Stock In. */
export const STORE_SOURCE_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: String(STORE_SOURCE.purchase), label: 'Purchase' },
  { value: String(STORE_SOURCE.donation), label: 'Donation' },
])

/** The reasons of a Stock Out. */
export const STORE_STOCK_OUT_REASON_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: String(STORE_STOCK_OUT_REASON.damage), label: 'Damage' },
  { value: String(STORE_STOCK_OUT_REASON.loss), label: 'Loss' },
  { value: String(STORE_STOCK_OUT_REASON.internalUse), label: 'Internal Use' },
  { value: String(STORE_STOCK_OUT_REASON.freeDistribution), label: 'Free Distribution' },
])

/** The words of the source of a Stock In, for the history. */
export const STORE_SOURCE_LABEL: Record<number, string> = { [STORE_SOURCE.purchase]: 'Purchase', [STORE_SOURCE.donation]: 'Donation' }

/** The words of the reason of a Stock Out, for the history. */
export const STORE_STOCK_OUT_REASON_LABEL: Record<number, string> = {
  [STORE_STOCK_OUT_REASON.damage]: 'Damage',
  [STORE_STOCK_OUT_REASON.loss]: 'Loss',
  [STORE_STOCK_OUT_REASON.internalUse]: 'Internal Use',
  [STORE_STOCK_OUT_REASON.freeDistribution]: 'Free Distribution',
}

/** The rows of the adjustment grid a page shows. */
export const STORE_ADJUSTMENT_PAGE_SIZE = 50

/** The name of the exported files. */
export const STORE_INVENTORY_EXPORT_FILE = Object.freeze({ balance: 'virtual-store-stock-balance.xlsx', lowStock: 'virtual-store-low-stock.xlsx', movements: 'virtual-store-stock-history.xlsx' } as const)

/** The routes the inventory screens use. */
export const STORE_INVENTORY_PATHS = Object.freeze({ print: '/store-inventory-print', rights: '/virtual-store/inventory' } as const)

//#endregion

//#region State

/** The tab of the staff page that `location.state` asks for (`{ tab }`), or `undefined`. */
export const storeStaffTabFrom = (state: unknown): StoreStaffTab | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  const { tab } = state
  return tab === 'overview' || tab === 'items' || tab === 'categories' || tab === 'inventory' || tab === 'sales' || tab === 'orders' || tab === 'delivery' || tab === 'payments' || tab === 'returns' || tab === 'reports' || tab === 'settings' ? tab : undefined
}

/** The sub-tab and the item the Inventory tab opens with (`location.state`: `{ tab: 'inventory', inventoryTab, itemId }`). */
export const storeInventoryOpenFrom = (state: unknown): { inventoryTab?: StoreInventoryTab; itemId?: number } => {
  if (typeof state !== 'object' || state === null) return {}
  const inventoryTab = 'inventoryTab' in state ? STORE_INVENTORY_TABS.find((item) => item.key === state.inventoryTab)?.key : undefined
  const itemId = 'itemId' in state && typeof state.itemId === 'number' ? toPositiveInt(String(state.itemId)) : undefined
  return { inventoryTab, itemId }
}

/** The list a stock print page received in `location.state`, or `undefined`. */
export const storeInventoryPrintStateFrom = (state: unknown): StoreInventoryPrintState | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state) || !('query' in state) || !('backTo' in state) || typeof state.backTo !== 'string') return undefined
  if (state.kind !== 'balance' && state.kind !== 'lowStock' && state.kind !== 'movements') return undefined
  const { query } = state
  if (typeof query !== 'object' || query === null || !('pageNumber' in query)) return undefined
  return state as StoreInventoryPrintState
}

/** One new key for one submission of a posting form: the API posts a key only once, so a double click or a retry cannot post twice. */
export const newSubmissionKey = (): string => crypto.randomUUID()

//#endregion

//#region Queries

/** The filters of the stock balance: ids as text (an empty text for all). */
export interface StoreBalanceFilters {
  categoryId: string
  availabilityId: string
}

/** No filter. */
export const emptyStoreBalanceFilters = (): StoreBalanceFilters => ({ categoryId: '', availabilityId: '' })

/** The query of the stock balance: the table state and the filters. */
export const toStockBalanceQuery = (filters: StoreBalanceFilters, state: TableState): StoreStockBalanceQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  availabilityId: toPositiveInt(filters.availabilityId),
})

/** The query of the low stock list. */
export const toLowStockQuery = (categoryId: string, state: TableState): StoreLowStockQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(categoryId),
})

/** The filters of the stock history: ids as text, and the days. */
export interface StoreMovementFilters {
  itemId: string
  categoryId: string
  movementType: string
  dateFrom: string
  dateTo: string
}

/** No filter. */
export const emptyStoreMovementFilters = (): StoreMovementFilters => ({ itemId: '', categoryId: '', movementType: '', dateFrom: '', dateTo: '' })

/** The query of the stock history: the table state and the filters (newest first until a column is chosen: the API's default). */
export const toStockMovementQuery = (filters: StoreMovementFilters, state: TableState): StoreStockMovementQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  itemId: toPositiveInt(filters.itemId),
  categoryId: toPositiveInt(filters.categoryId),
  movementType: toPositiveInt(filters.movementType),
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

/** The filters of the movement report: the period and a category. */
export interface StoreReportFilters {
  categoryId: string
  dateFrom: string
  dateTo: string
}

/** The period of the API's default (this month up to today). */
export const emptyStoreReportFilters = (): StoreReportFilters => ({ categoryId: '', dateFrom: '', dateTo: '' })

/** The query of the movement report. */
export const toMovementReportQuery = (filters: StoreReportFilters, state: TableState): StoreMovementReportQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

//#endregion

//#region Forms

/** The words of an item option of the item select. */
export const stockItemOptionLabel = (option: StoreStockItemOption): string => `${option.code ? `${option.code} - ` : ''}${option.name} (${String(option.quantity)}${option.unitName ? ` ${option.unitName}` : ''})`

/** An empty Stock In form, for an item when one is known. */
export const emptyStockIn = (itemId?: number): StoreStockInFormValues => ({ itemId: itemId === undefined ? '' : String(itemId), quantity: '', sourceType: '', movementDate: '', reference: '', notes: '' })

/** An empty Stock Out form. */
export const emptyStockOut = (itemId?: number): StoreStockOutFormValues => ({ itemId: itemId === undefined ? '' : String(itemId), quantity: '', reasonCode: '', movementDate: '', reference: '', notes: '' })

/** An empty Adjustment form. */
export const emptyAdjustment = (itemId?: number): StoreAdjustmentFormValues => ({ itemId: itemId === undefined ? '' : String(itemId), countedQuantity: '', reason: '', movementDate: '', reference: '', notes: '' })

/** The body of a Stock In. */
export const toStockInInput = (v: StoreStockInFormValues, idempotencyKey: string): StoreStockInInput => ({
  itemId: toPositiveInt(v.itemId) ?? 0,
  quantity: toNumberOrUndefined(v.quantity) ?? 0,
  sourceType: toPositiveInt(v.sourceType) ?? 0,
  movementDate: emptyToUndefined(v.movementDate),
  reference: emptyToUndefined(v.reference.trim()),
  notes: emptyToUndefined(v.notes.trim()),
  idempotencyKey,
})

/** The body of a Stock Out. */
export const toStockOutInput = (v: StoreStockOutFormValues, idempotencyKey: string): StoreStockOutInput => ({
  itemId: toPositiveInt(v.itemId) ?? 0,
  quantity: toNumberOrUndefined(v.quantity) ?? 0,
  reasonCode: toPositiveInt(v.reasonCode) ?? 0,
  movementDate: emptyToUndefined(v.movementDate),
  reference: emptyToUndefined(v.reference.trim()),
  notes: emptyToUndefined(v.notes.trim()),
  idempotencyKey,
})

/** The body of an Adjustment. */
export const toAdjustmentInput = (v: StoreAdjustmentFormValues, idempotencyKey: string): StoreAdjustmentInput => ({
  itemId: toPositiveInt(v.itemId) ?? 0,
  countedQuantity: toNumberOrUndefined(v.countedQuantity) ?? 0,
  reason: v.reason.trim(),
  movementDate: emptyToUndefined(v.movementDate),
  reference: emptyToUndefined(v.reference.trim()),
  notes: emptyToUndefined(v.notes.trim()),
  idempotencyKey,
})

/** The grid of the bulk adjustment: one empty count for each listed item. */
export const adjustmentGridValues = (rows: StoreStockBalanceRow[]): StoreBulkAdjustmentFormValues => ({
  rows: rows.map((row) => ({ itemId: row.id, name: row.name, current: row.quantity, counted: '' })),
  reason: '',
})

/** The body of a bulk adjustment: the rows that were filled in and differ from the current quantity. */
export const toBulkAdjustmentInput = (v: StoreBulkAdjustmentFormValues, idempotencyKey: string): StoreBulkAdjustmentInput => ({
  rows: v.rows
    .filter((row) => row.counted !== '' && toNumberOrUndefined(row.counted) !== row.current)
    .map((row) => ({ itemId: row.itemId, countedQuantity: toNumberOrUndefined(row.counted) ?? 0 })),
  reason: v.reason.trim(),
  idempotencyKey,
})

/** The body of a Reversal. */
export const toReversalInput = (movementId: number, v: StoreReversalFormValues, idempotencyKey: string): StoreReversalInput => ({ movementId, reason: v.reason.trim(), idempotencyKey })

//#endregion
