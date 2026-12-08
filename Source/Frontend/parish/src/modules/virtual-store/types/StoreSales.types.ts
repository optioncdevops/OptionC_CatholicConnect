import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Options and settings

/** What the New Sale form needs from the store (`GetSaleOptions`): the tax, the currency and the discount limit of the signed-in role. */
export interface StoreSaleOptions {
  taxRate: number
  currency: string | null
  receiptPrefix: string
  /** True for the roles that may give any discount (the Admin and the Pastor); the others are held to `maxDiscountPercent`. */
  canDiscountAny: boolean
  maxDiscountPercent: number
  returnPeriodDays: number | null
  storeName: string | null
  isEnabled: boolean
}

/** The sales settings of the parish (`GetSalesSettings`). */
export interface StoreSalesSetting {
  taxRate: number
  receiptPrefix: string
  receiptFooter: string | null
  returnPeriodDays: number | null
  staffMaxDiscountPercent: number
  currency: string | null
}

/** The body of `SaveSalesSettings`. */
export interface StoreSalesSettingInput {
  taxRate: number
  receiptPrefix: string
  receiptFooter?: string
  returnPeriodDays?: number
  staffMaxDiscountPercent: number
}

/** The values of the Sales Settings form (numbers as text). */
export interface StoreSalesSettingFormValues {
  taxRate: string
  receiptPrefix: string
  receiptFooter: string
  returnPeriodDays: string
  staffMaxDiscountPercent: string
}

//#endregion

//#region Sales

/** One item the New Sale offers (`SearchSaleItems`): sellable, with its current price and the stock that can be sold. */
export interface StoreSaleItemOption {
  itemId: number
  code: string | null
  name: string
  categoryName: string | null
  price: number
  quantity: number
  unitName: string | null
}

/** The search of the item select of the New Sale (at most 30 answers, unpaged). */
export interface StoreSaleItemSearchQuery {
  search?: string
  categoryId?: number
}

/** One member the New Sale offers (`SearchSaleMembers`). */
export interface StoreSaleMemberOption {
  memberId: number
  fullName: string
  mobile: string | null
  email: string | null
}

/** The search of the member select of the New Sale (at most 20 answers, unpaged). */
export interface StoreSaleMemberSearchQuery {
  search?: string
}

/** One row of the sales history (`GetSales`). */
export interface StoreSaleRow {
  saleId: number
  receiptNumber: string
  saleDate: string
  customerName: string | null
  memberId: number | null
  subtotal: number
  discountAmount: number
  taxAmount: number
  total: number
  status: number
  createdAt: string
  itemCount: number
  paymentMethods: string | null
}

/** The query of the sales history. */
export interface StoreSaleQuery extends PageQuery {
  dateFrom?: string
  dateTo?: string
  paymentMethod?: number
  saleStatus?: number
  memberId?: number
}

/** The cards of the sales history (`GetSalesSummary`). */
export interface StoreSalesSummary {
  salesCount: number
  grossSales: number
  discounts: number
  tax: number
  totalSales: number
  returnsTotal: number
  netSales: number
}

/** The period of the summary and of the reports (the API's default is this month up to today). */
export interface StorePeriodQuery {
  dateFrom?: string
  dateTo?: string
}

/** One line of a sale; the price, discount and tax were saved when the sale was made. */
export interface StoreSaleLine {
  lineId: number
  /** Null for the delivery fee line of a delivery sale. */
  itemId: number | null
  itemName: string
  itemCode: string | null
  quantity: number
  unitPrice: number
  lineSubtotal: number
  discountAmount: number
  taxAmount: number
  lineTotal: number
  returnedQuantity: number
  returnableQuantity: number
  refundedAmount: number
}

/** One payment of a sale. */
export interface StoreSalePayment {
  paymentId: number
  method: number
  methodName: string
  amount: number
  reference: string | null
}

/** A return recorded against a sale. */
export interface StoreSaleReturnSummary {
  returnId: number
  returnNumber: string
  returnDate: string
  refundAmount: number
  refundMethod: number
}

/** One sale for the receipt or a return (`GetSale`, `GetSaleForReturn`): the header with the store's letterhead values, the lines, the payments and the returns. */
export interface StoreSaleHeader {
  saleId: number
  receiptNumber: string
  saleDate: string
  memberId: number | null
  memberName: string | null
  customerName: string | null
  subtotal: number
  discountType: number | null
  discountValue: number
  discountAmount: number
  taxRate: number
  taxAmount: number
  total: number
  amountPaid: number
  changeDue: number
  currency: string | null
  status: number
  notes: string | null
  createdAt: string
  createdByName: string | null
  storeName: string | null
  location: string | null
  contactPhone: string | null
  receiptFooter: string | null
  refundedTotal: number
  returnPeriodDays: number | null
  returnAllowedUntil: string | null
  canReturn: boolean
}

/** One sale as the API answers it: the header, the lines, the payments and the returns. */
export interface StoreSale {
  header: StoreSaleHeader
  lines: StoreSaleLine[]
  payments: StoreSalePayment[]
  returns: StoreSaleReturnSummary[]
}

/** One line of the body of `SaveSale`: the price is the server's, never sent. */
export interface StoreSaleLineInput {
  itemId: number
  quantity: number
}

/** One payment of the body of `SaveSale`; the reference is a check number or an approval code, never a card number. */
export interface StoreSalePaymentInput {
  method: number
  amount: number
  reference?: string
}

/** The body of `SaveSale`. */
export interface StoreSaleInput {
  memberId?: number
  customerName?: string
  discountType?: number
  discountValue?: number
  notes?: string
  idempotencyKey: string
  lines: StoreSaleLineInput[]
  payments: StoreSalePaymentInput[]
}

/** The outcome of `SaveSale`. */
export interface StoreSalePost {
  result: number
  saleId: number | null
  receiptNumber: string | null
  total: number | null
  changeDue: number | null
  replayed: boolean
  failedItemId: number | null
}

/** One line of the New Sale form: the item as the select showed it and the quantity as typed. */
export interface StoreSaleLineFormValues {
  itemId: number
  name: string
  code: string
  price: number
  available: number
  quantity: string
}

/** One payment row of the New Sale form (amount as text). */
export interface StoreSalePaymentFormValues {
  method: string
  amount: string
  reference: string
}

/** The values of the New Sale form. */
export interface StoreSaleFormValues {
  memberId: string
  customerName: string
  discountType: string
  discountValue: string
  notes: string
  lines: StoreSaleLineFormValues[]
  payments: StoreSalePaymentFormValues[]
}

/** The figures worked out on the screen from the lines, the discount and the tax rate; a preview, the server's figures are the receipt. */
export interface StoreSaleTotals {
  subtotal: number
  discount: number
  tax: number
  total: number
}

/** The values of the filters of the sales history (ids and numbers as text). */
export interface StoreSaleFilters {
  dateFrom: string
  dateTo: string
  paymentMethod: string
  saleStatus: string
}

/** The sale the receipt print page prints (`location.state`). */
export interface StoreReceiptPrintState {
  saleId: number
  backTo: string
  /** True when the receipt is the signed-in member's own (read through the shop endpoint). */
  mine: boolean
  /** The tab of the store page to open on Back (the Orders tab when the receipt was opened from an order); empty for the default. */
  backTab: string | undefined
}

//#endregion

//#region Returns

/** One row of the returns list (`GetReturns`). */
export interface StoreReturnRow {
  returnId: number
  returnNumber: string
  returnDate: string
  saleId: number
  receiptNumber: string
  customerName: string | null
  refundMethod: number
  refundMethodName: string
  refundAmount: number
  reason: string
  unitCount: number
  approvedByName: string | null
}

/** The totals under the returns list. */
export interface StoreReturnTotals {
  totalCount: number
  refundTotal: number
}

/** The answer of `GetReturns`: one page and the totals of every matching return. */
export interface StoreReturnList {
  page: PagedResult<StoreReturnRow>
  totals: StoreReturnTotals
}

/** The query of the returns list. */
export interface StoreReturnQuery extends PageQuery {
  dateFrom?: string
  dateTo?: string
  saleId?: number
}

/** One line of a return. */
export interface StoreReturnLine {
  returnLineId: number
  saleLineId: number
  itemId: number
  itemName: string
  itemCode: string | null
  quantity: number
  refundAmount: number
  restock: boolean
}

/** One return (`GetReturn`). */
export interface StoreReturnHeader {
  returnId: number
  returnNumber: string
  returnDate: string
  saleId: number
  receiptNumber: string
  reason: string
  refundMethod: number
  refundAmount: number
  customerName: string | null
  refundMethodName: string
  notes: string | null
  createdAt: string
  approvedByName: string | null
  currency: string | null
  storeName: string | null
}

/** One return as the API answers it: the header and the lines. */
export interface StoreReturn {
  header: StoreReturnHeader
  lines: StoreReturnLine[]
}

/** How a sale is looked up for a return: by its id or by its receipt number. */
export interface StoreSaleLookupQuery {
  saleId?: number
  receiptNumber?: string
}

/** One line of the body of `SaveReturn`. */
export interface StoreReturnLineInput {
  saleLineId: number
  quantity: number
  restock: boolean
}

/** The body of `SaveReturn`. */
export interface StoreReturnInput {
  saleId: number
  reason: string
  refundMethod: number
  notes?: string
  idempotencyKey: string
  lines: StoreReturnLineInput[]
}

/** The outcome of `SaveReturn`. */
export interface StoreReturnPost {
  result: number
  returnId: number | null
  returnNumber: string | null
  refundAmount: number | null
  replayed: boolean
  failedLineId: number | null
}

/** One line of the New Return form: the quantity to return (as text) and whether it goes back on the shelf. */
export interface StoreReturnLineFormValues {
  saleLineId: number
  name: string
  returnable: number
  quantity: string
  restock: boolean
}

/** The values of the New Return form. */
export interface StoreReturnFormValues {
  reason: string
  refundMethod: string
  notes: string
  lines: StoreReturnLineFormValues[]
}

/** The values of the filters of the returns list. */
export interface StoreReturnFilters {
  dateFrom: string
  dateTo: string
}

//#endregion

//#region Reports

/** The tabs of the Sales tab. */
export type StoreSalesSubTab = 'newSale' | 'history' | 'settings'

/** The tabs of the Returns tab. */
export type StoreReturnsSubTab = 'list' | 'newReturn'

/** The tabs of the Reports tab. */
export type StoreReportsSubTab = 'daily' | 'items' | 'payments'

/** One day of the daily sales report (`GetDailySales`). */
export interface StoreDailySalesRow {
  reportDate: string
  salesCount: number
  subtotal: number
  discount: number
  tax: number
  total: number
  returnsCount: number
  returnsAmount: number
  netSales: number
}

/** The totals of the daily sales report. */
export interface StoreDailySalesTotals {
  salesCount: number
  subtotal: number
  discount: number
  tax: number
  total: number
  returnsCount: number
  returnsAmount: number
  netSales: number
  dateFrom: string
  dateTo: string
}

/** The daily sales report: one page of days and the totals of the period. */
export interface StoreDailySalesReport {
  page: PagedResult<StoreDailySalesRow>
  totals: StoreDailySalesTotals
}

/** One item of the item sales report (`GetItemSales`). */
export interface StoreItemSalesRow {
  itemId: number
  itemCode: string | null
  itemName: string
  categoryName: string | null
  quantitySold: number
  quantityReturned: number
  netQuantity: number
  grossAmount: number
  refundedAmount: number
  netAmount: number
}

/** The totals of the item sales report. */
export interface StoreItemSalesTotals {
  totalItems: number
  quantitySold: number
  quantityReturned: number
  grossAmount: number
  refundedAmount: number
  netAmount: number
}

/** The item sales report: one page of items and the totals of the period. */
export interface StoreItemSalesReport {
  page: PagedResult<StoreItemSalesRow>
  totals: StoreItemSalesTotals
}

/** One payment method of the payment summary (`GetPaymentSummary`). */
export interface StorePaymentSummaryRow {
  method: number
  methodName: string
  paymentsCount: number
  received: number
  refundsCount: number
  refunds: number
  net: number
}

/** The totals of the payment summary. */
export interface StorePaymentSummaryTotals {
  paymentsCount: number
  received: number
  refundsCount: number
  refunds: number
  net: number
  dateFrom: string
  dateTo: string
}

/** The payment summary: the four methods and the totals. */
export interface StorePaymentSummary {
  rows: StorePaymentSummaryRow[]
  totals: StorePaymentSummaryTotals
}

/** The query of the daily sales report. */
export interface StoreDailySalesQuery extends PageQuery, StorePeriodQuery {}

/** The query of the item sales report. */
export interface StoreItemSalesQuery extends PageQuery, StorePeriodQuery {
  categoryId?: number
}

/** The filters of the item sales report. */
export interface StoreSalesReportFilters {
  dateFrom: string
  dateTo: string
  categoryId: string
}

//#endregion
