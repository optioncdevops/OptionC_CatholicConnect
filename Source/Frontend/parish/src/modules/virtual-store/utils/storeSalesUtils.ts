import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StoreDailySalesQuery, StoreItemSalesQuery, StoreReceiptPrintState, StoreSalesReportFilters, StoreReturnFilters, StoreReturnFormValues, StoreReturnInput, StoreReturnQuery, StoreSale, StoreSaleFilters,
  StoreSaleFormValues, StoreSaleInput, StoreSaleItemOption, StoreSaleLineFormValues, StoreSalePaymentFormValues, StoreSaleQuery, StoreSalesSetting, StoreSalesSettingFormValues,
  StoreSalesSettingInput, StoreSalesSubTab, StoreSaleTotals, StorePeriodQuery,
} from '../types/StoreSales.types'
import { STORE_DISCOUNT_TYPE, STORE_PAYMENT_METHOD, STORE_SALE_STATUS } from '../validators/StoreSales.validator'

//#region Constants

/** The routes the sales screens use: the three rights rows (feature 120, 121, 122) and the receipt print page. */
export const STORE_SALES_PATHS = Object.freeze({ rights: '/virtual-store/sales', returnsRights: '/virtual-store/returns', reportsRights: '/virtual-store/reports', print: '/store-receipt-print' } as const)

/** The sub-tabs of the Sales tab, in order. */
export const STORE_SALES_TABS: readonly { key: StoreSalesSubTab; id: string; label: string }[] = Object.freeze([
  { key: 'newSale', id: 'tabStoreSalesNewSale', label: 'New Sale' },
  { key: 'history', id: 'tabStoreSalesHistory', label: 'Sales History' },
])

/** The sub-tabs of the Returns tab, in order. */
export const STORE_RETURNS_TABS: readonly { key: 'list' | 'newReturn'; id: string; label: string }[] = Object.freeze([
  { key: 'list', id: 'tabStoreReturnsList', label: 'Returns' },
  { key: 'newReturn', id: 'tabStoreReturnsNew', label: 'New Return' },
])

/** The sub-tabs of the Reports tab, in order. */
export const STORE_REPORTS_TABS: readonly { key: 'daily' | 'items' | 'payments'; id: string; label: string }[] = Object.freeze([
  { key: 'daily', id: 'tabStoreReportsDaily', label: 'Daily Sales' },
  { key: 'items', id: 'tabStoreReportsItems', label: 'Item Sales' },
  { key: 'payments', id: 'tabStoreReportsPayments', label: 'Payment Summary' },
])

/** The words of the payment and refund methods. */
/** The payment methods of a sale as one text for the receipt (each method once, in the order paid), or `-` when none was recorded. */
export const paymentMethodText = (payments: readonly { method: number }[]): string => {
  const labels = [...new Set(payments.map((payment) => STORE_PAYMENT_METHOD_LABEL[payment.method] ?? 'Other'))]
  return labels.length === 0 ? '-' : labels.join(', ')
}

export const STORE_PAYMENT_METHOD_LABEL: Record<number, string> = {
  [STORE_PAYMENT_METHOD.cash]: 'Cash',
  [STORE_PAYMENT_METHOD.card]: 'Card',
  [STORE_PAYMENT_METHOD.check]: 'Check',
  [STORE_PAYMENT_METHOD.other]: 'Other',
}

/** The payment and refund methods of a select. */
export const STORE_PAYMENT_METHOD_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  Object.entries(STORE_PAYMENT_METHOD_LABEL).map(([value, label]) => ({ value, label })),
)

/** The refund methods of a return: the card only, because every order is paid online and its money goes back to the card. */
export const STORE_REFUND_METHOD_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  STORE_PAYMENT_METHOD_OPTIONS.filter((option) => option.value === String(STORE_PAYMENT_METHOD.card)),
)

/** The kinds of discount of a select. */
export const STORE_DISCOUNT_TYPE_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: String(STORE_DISCOUNT_TYPE.percent), label: 'Percent' },
  { value: String(STORE_DISCOUNT_TYPE.amount), label: 'Amount' },
])

/** The label and tone of the status of a sale. */
export const STORE_SALE_STATUS_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_SALE_STATUS.completed]: { label: 'Completed', tone: 'success' },
  [STORE_SALE_STATUS.partiallyReturned]: { label: 'Partially Returned', tone: 'warning' },
  [STORE_SALE_STATUS.fullyReturned]: { label: 'Fully Returned', tone: 'neutral' },
}

/** The statuses a sales history can be filtered by. */
export const STORE_SALE_STATUS_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  Object.entries(STORE_SALE_STATUS_VIEW).map(([value, view]) => ({ value, label: view.label })),
)

/** The name of the exported files. */
export const STORE_SALES_EXPORT_FILE = Object.freeze({
  sales: 'virtual-store-sales.xlsx',
  returns: 'virtual-store-returns.xlsx',
  daily: 'virtual-store-daily-sales.xlsx',
  items: 'virtual-store-item-sales.xlsx',
  payments: 'virtual-store-payment-summary.xlsx',
} as const)

//#endregion

//#region State

/** The sale the receipt print page received in `location.state`, or `undefined`. */
export const storeReceiptPrintStateFrom = (state: unknown): StoreReceiptPrintState | undefined => {
  if (typeof state !== 'object' || state === null || !('saleId' in state) || typeof state.saleId !== 'number' || !('backTo' in state) || typeof state.backTo !== 'string') return undefined
  return { saleId: state.saleId, backTo: state.backTo, mine: 'mine' in state && state.mine === true, backTab: 'backTab' in state && typeof state.backTab === 'string' ? state.backTab : undefined }
}

//#endregion

//#region Money

/** An amount with its currency code (`USD 12.50`); an empty text when there is no amount. */
export const moneyText = (amount: number | null | undefined, currency: string | null | undefined): string => (amount === null || amount === undefined ? '' : joinFilled([currency, formatAmount(amount)], ' '))

/** A figure rounded to cents. */
const roundCents = (value: number): number => Math.round(value * 100) / 100

/** The whole quantity a text holds, or 0 when it holds none (a line with no quantity yet costs nothing). */
const quantityOf = (text: string): number => toPositiveInt(text) ?? 0

/**
 * The figures of a sale worked out on the screen, the way the server works them out: the subtotal of the lines, the discount (percent or amount of the subtotal, never more than
 * the subtotal), the tax on each line after its share of the discount (the last line takes the rounding remainder), and the total. A preview only: the receipt shows the server's.
 */
export const calculateSale = (v: Pick<StoreSaleFormValues, 'lines' | 'discountType' | 'discountValue'>, taxRate: number): StoreSaleTotals => {
  const subtotals = v.lines.map((line) => roundCents(line.price * quantityOf(line.quantity)))
  const subtotal = roundCents(subtotals.reduce((sum, value) => sum + value, 0))
  const value = toNumberOrUndefined(v.discountValue) ?? 0
  const wanted = v.discountType === String(STORE_DISCOUNT_TYPE.percent) ? roundCents((subtotal * value) / 100) : v.discountType === String(STORE_DISCOUNT_TYPE.amount) ? value : 0
  const discount = Math.min(Math.max(roundCents(wanted), 0), subtotal)
  let allocated = 0
  let tax = 0
  subtotals.forEach((lineSubtotal, index) => {
    const share = index === subtotals.length - 1 ? roundCents(discount - allocated) : subtotal === 0 ? 0 : roundCents((discount * lineSubtotal) / subtotal)
    allocated = roundCents(allocated + share)
    tax = roundCents(tax + roundCents(((lineSubtotal - share) * taxRate) / 100))
  })
  return { subtotal, discount, tax, total: roundCents(subtotal - discount + tax) }
}

/** The change to give back: what was paid above the total (never below 0). */
export const changeDue = (paid: number, total: number): number => Math.max(roundCents(paid - total), 0)

/** What the payments of the form add up to. */
export const paymentsTotal = (payments: readonly StoreSalePaymentFormValues[]): number => roundCents(payments.reduce((sum, payment) => sum + (toNumberOrUndefined(payment.amount) ?? 0), 0))

/** What is still to pay (never below 0). */
export const balanceDue = (paid: number, total: number): number => Math.max(roundCents(total - paid), 0)

/** The body of a sale: the price of a line is not sent, the server uses the item's current price. */
export const toSaleInput = (v: StoreSaleFormValues, idempotencyKey: string): StoreSaleInput => ({
  memberId: toPositiveInt(v.memberId),
  customerName: toPositiveInt(v.memberId) === undefined ? emptyToUndefined(v.customerName) : undefined,
  discountType: toPositiveInt(v.discountType),
  discountValue: v.discountType === '' ? undefined : toNumberOrUndefined(v.discountValue),
  notes: emptyToUndefined(v.notes),
  idempotencyKey,
  lines: v.lines.map((line) => ({ itemId: line.itemId, quantity: quantityOf(line.quantity) })),
  payments: v.payments.map((payment) => ({ method: toPositiveInt(payment.method) ?? 0, amount: toNumberOrUndefined(payment.amount) ?? 0, reference: emptyToUndefined(payment.reference) })),
})

//#endregion

//#region Queries

/** No filter on the sales history. */
export const emptyStoreSaleFilters = (): StoreSaleFilters => ({ dateFrom: '', dateTo: '', paymentMethod: '', saleStatus: '' })

/** The query of the sales history: the table state and the filters (newest first until a column is chosen: the API's default). */
export const toSaleQuery = (filters: StoreSaleFilters, state: TableState): StoreSaleQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
  paymentMethod: toPositiveInt(filters.paymentMethod),
  saleStatus: toPositiveInt(filters.saleStatus),
})

/** The period of the summary cards and of the payment summary (the API's default is this month up to today). */
export const toPeriodQuery = (dateFrom: string, dateTo: string): StorePeriodQuery => ({ dateFrom: emptyToUndefined(dateFrom), dateTo: emptyToUndefined(dateTo) })

/** No filter on the returns list. */
export const emptyStoreReturnFilters = (): StoreReturnFilters => ({ dateFrom: '', dateTo: '' })

/** The query of the returns list. */
export const toReturnQuery = (filters: StoreReturnFilters, state: TableState): StoreReturnQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

/** The period of the API's default (this month up to today) and no category. */
export const emptyStoreSalesReportFilters = (): StoreSalesReportFilters => ({ dateFrom: '', dateTo: '', categoryId: '' })

/** The query of the daily sales report. */
export const toDailySalesQuery = (filters: StoreSalesReportFilters, state: TableState): StoreDailySalesQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

/** The query of the item sales report. */
export const toItemSalesQuery = (filters: StoreSalesReportFilters, state: TableState): StoreItemSalesQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
  categoryId: toPositiveInt(filters.categoryId),
})

//#endregion

//#region Forms

/** A whole number from a text, 0 included; `undefined` for an empty or invalid text. */
function toPositiveIntOrZero(text: string): number | undefined {
  const value = toNumberOrUndefined(text)
  return value !== undefined && Number.isInteger(value) && value >= 0 ? value : undefined
}

/** An empty New Sale form: no line yet and one cash payment row. */
export const emptySale = (): StoreSaleFormValues => ({ memberId: '', customerName: '', discountType: '', discountValue: '', notes: '', lines: [], payments: [emptySalePayment()] })

/** An empty payment row (cash). */
export const emptySalePayment = (): StoreSalePaymentFormValues => ({ method: String(STORE_PAYMENT_METHOD.cash), amount: '', reference: '' })

/** The words of an item option of the item select. */
export const saleItemOptionLabel = (option: StoreSaleItemOption, currency: string | null): string =>
  `${option.code ? `${option.code} - ` : ''}${option.name} (${moneyText(option.price, currency)}, ${String(option.quantity)}${option.unitName ? ` ${option.unitName}` : ''} In Stock)`

/** A new line of the sale from the item the select chose, with a quantity of 1. */
export const saleLineFromOption = (option: StoreSaleItemOption): StoreSaleLineFormValues => ({
  itemId: option.itemId,
  name: option.name,
  code: option.code ?? '',
  price: option.price,
  available: option.quantity,
  quantity: '1',
})

/** The New Return form for a sale: one row for each line that still has units that can be returned, with no quantity chosen, back on the shelf, and the method of the first payment. */
export const returnFormValues = (sale: StoreSale): StoreReturnFormValues => ({
  reason: '',
  refundMethod: String(STORE_PAYMENT_METHOD.card),
  notes: '',
  lines: sale.lines
    .filter((line) => line.returnableQuantity > 0)
    .map((line) => ({ saleLineId: line.lineId, name: line.itemName, returnable: line.returnableQuantity, quantity: '', restock: true })),
})

/** The body of a return: the lines that got a quantity above 0. */
export const toReturnInput = (saleId: number, v: StoreReturnFormValues, idempotencyKey: string): StoreReturnInput => ({
  saleId,
  reason: v.reason.trim(),
  refundMethod: toPositiveInt(v.refundMethod) ?? 0,
  notes: emptyToUndefined(v.notes),
  idempotencyKey,
  lines: v.lines.filter((line) => toPositiveInt(line.quantity) !== undefined).map((line) => ({ saleLineId: line.saleLineId, quantity: toPositiveInt(line.quantity) ?? 0, restock: line.restock })),
})

/** An empty Sales Settings form. */
export const emptySalesSetting = (): StoreSalesSettingFormValues => ({ taxRate: '0', receiptPrefix: 'R', receiptFooter: '', returnPeriodDays: '', staffMaxDiscountPercent: '10' })

/** The Sales Settings form for the settings the API sent. */
export const toSalesSettingFormValues = (setting: StoreSalesSetting): StoreSalesSettingFormValues => ({
  taxRate: String(setting.taxRate),
  receiptPrefix: setting.receiptPrefix,
  receiptFooter: setting.receiptFooter ?? '',
  returnPeriodDays: intToText(setting.returnPeriodDays),
  staffMaxDiscountPercent: String(setting.staffMaxDiscountPercent),
})

/** The body of `SaveSalesSettings`: an empty return period means no limit. */
export const toSalesSettingInput = (v: StoreSalesSettingFormValues): StoreSalesSettingInput => ({
  taxRate: 0,
  receiptPrefix: v.receiptPrefix.trim(),
  receiptFooter: emptyToUndefined(v.receiptFooter),
  returnPeriodDays: toPositiveIntOrZero(v.returnPeriodDays),
  staffMaxDiscountPercent: toNumberOrUndefined(v.staffMaxDiscountPercent) ?? 0,
})

//#endregion
