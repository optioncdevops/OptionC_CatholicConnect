import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import type { StoreOfficeOrderHistory, StoreOrderLine } from './StoreOrders.types'
import type { StoreSalePaymentInput } from './StoreSales.types'

//#region Address and fee (member)

/** The delivery address as typed (all text). */
export interface StoreDeliveryAddressFormValues {
  recipientName: string
  phone: string
  addressLine1: string
  addressLine2: string
  city: string
  state: string
  zip: string
  instructions: string
}

/** The `address` of `PlaceOrder`: required for a delivery, ignored for a pickup. */
export interface StoreDeliveryAddressInput {
  recipientName: string
  phone: string
  addressLine1: string
  addressLine2?: string
  city: string
  state: string
  zip: string
  instructions?: string
}

/** The fee for a ZIP with the figures of the cart (`GetDeliveryFee`). */
export interface StoreDeliveryFee {
  zoneId: number
  zoneName: string
  zoneFee: number
  freeAbove: number | null
  deliveryFee: number
  isFree: boolean
  subtotal: number
  taxAmount: number
  total: number
}

/** The columns every delivery zone answer has. */
export interface StoreDeliveryZoneBase {
  zoneId: number
  name: string
  zipPrefixes: string
  fee: number
  freeAbove: number | null
}

/** One zone a member can be delivered to (`GetMyDeliveryZones`). */
export type StoreMyDeliveryZone = StoreDeliveryZoneBase

/** The delivery block of My Order: the member's own address, carrier and tracking number (no staff text). */
export interface StoreMyDelivery {
  recipientName: string
  phone: string
  addressLine1: string
  addressLine2: string | null
  city: string
  state: string
  zip: string
  instructions: string | null
  carrier: string | null
  trackingNumber: string | null
  shippedAt: string | null
  deliveredAt: string | null
}

//#endregion

//#region Zones (office)

/** One row of the zones list (`GetDeliveryZones`). */
export interface StoreDeliveryZoneRow extends StoreDeliveryZoneBase {
  isActive: boolean
  openOrders: number
  updatedAt: string | null
}

/** One zone (`GetDeliveryZone`). */
export interface StoreDeliveryZone extends StoreDeliveryZoneBase {
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

/** The query of the zones list. */
export interface StoreDeliveryZoneQuery extends PageQuery {
  isActive?: boolean
}

/** The body of `SaveDeliveryZone`: `zoneId` is null for a new zone. */
export interface StoreDeliveryZoneSaveInput {
  zoneId: number | null
  name: string
  zipPrefixes: string
  fee: number
  freeAbove: number | null
  isActive: boolean
}

/** The outcome of `SaveDeliveryZone`. */
export interface StoreDeliveryZoneOutcome {
  result: number
  zoneId: number | null
  conflictZoneId: number | null
}

/** The values of the Delivery Zone form (amounts as text). */
export interface StoreDeliveryZoneFormValues {
  name: string
  zipPrefixes: string
  fee: string
  freeAbove: string
  isActive: boolean
}

//#endregion

//#region Delivery queue (office)

/** One row of the delivery queue (`GetDeliveries`): the city and the ZIP only, never the full address. */
export interface StoreDeliveryRow {
  orderId: number
  orderNumber: string
  status: number
  statusName: string
  recipientName: string
  city: string
  zip: string
  zoneId: number | null
  zoneName: string | null
  total: number
  deliveryFee: number
  currency: string | null
  unitCount: number
  carrier: string | null
  trackingNumber: string | null
  createdAt: string
  shippedAt: string | null
  deliveredAt: string | null
}

/** The cards of the delivery queue. */
export interface StoreDeliveryCards {
  newCount: number
  confirmedCount: number
  packedCount: number
  shippedCount: number
  outForDeliveryCount: number
  deliveredCount: number
  deliveryFailedCount: number
  returnedCount: number
  cancelledCount: number
  openCount: number
}

/** The answer of `GetDeliveries`: one page of rows and the cards. */
export interface StoreDeliveryQueue extends PagedResult<StoreDeliveryRow> {
  cards: StoreDeliveryCards
}

/** The query of the delivery queue. */
export interface StoreDeliveryQuery extends PageQuery {
  orderStatus?: number
  zoneId?: number
  dateFrom?: string
  dateTo?: string
}

/** The values of the filters of the delivery queue (numbers and dates as text). */
export interface StoreDeliveryFilters {
  orderStatus: string
  zoneId: string
  dateFrom: string
  dateTo: string
}

/** The header of a delivery order for the office, with the full address (`GetDelivery`). */
export interface StoreDeliveryHeader {
  orderId: number
  orderNumber: string
  status: number
  statusName: string
  memberId: number
  memberName: string
  subtotal: number
  taxRate: number
  taxAmount: number
  deliveryFee: number
  total: number
  currency: string | null
  notes: string | null
  expiresAt: string
  zoneId: number | null
  zoneName: string | null
  recipientName: string
  phone: string
  addressLine1: string
  addressLine2: string | null
  city: string
  state: string
  zip: string
  instructions: string | null
  carrier: string | null
  trackingNumber: string | null
  shippedAt: string | null
  deliveredAt: string | null
  failureReason: string | null
  saleId: number | null
  receiptNumber: string | null
  createdAt: string
  updatedAt: string
}

/** One delivery order with its lines and history (`GetDelivery`). */
export interface StoreDeliveryDetail {
  header: StoreDeliveryHeader
  lines: StoreOrderLine[]
  history: StoreOfficeOrderHistory[]
}

//#endregion

//#region Steps (office)

/** The body of `PackDelivery` and `MarkOutForDelivery`. */
export interface StoreDeliveryStepInput {
  orderId: number
  note?: string
}

/** The body of `ShipDelivery`. */
export interface StoreDeliveryShipInput {
  orderId: number
  carrier: string
  trackingNumber?: string
  note?: string
}

/** The body of `MarkDelivered`: the payment taken at hand-over. */
export interface StoreDeliveryDeliveredInput {
  orderId: number
  idempotencyKey: string
  notes?: string
  payments: StoreSalePaymentInput[]
}

/** The body of `MarkDeliveryFailed`. */
export interface StoreDeliveryFailedInput {
  orderId: number
  reason: string
}

/** The body of `ReturnDeliveryToParish`. */
export interface StoreDeliveryReturnInput {
  orderId: number
  damagedItemIds: number[]
  note?: string
}

/** The outcome of `PackDelivery`, `ShipDelivery`, `MarkOutForDelivery` and `MarkDeliveryFailed`. */
export interface StoreDeliveryStepOutcome {
  result: number
  orderId: number | null
  orderNumber: string | null
  memberId: number | null
  memberUserId: number | null
  status: number | null
  failedItemId?: number | null
}

/** The outcome of `MarkDelivered`. */
export interface StoreDeliveryDeliveredOutcome {
  result: number
  orderId: number | null
  saleId: number | null
  receiptNumber: string | null
  total: number | null
  changeDue: number | null
  replayed: boolean
  orderNumber: string | null
  status: number | null
}

/** The outcome of `ReturnDeliveryToParish`. */
export interface StoreDeliveryReturnOutcome extends StoreDeliveryStepOutcome {
  restockedUnits: number | null
  damagedUnits: number | null
}

/** The values of the Ship form. */
export interface StoreDeliveryShipFormValues {
  carrier: string
  trackingNumber: string
  note: string
}

/** The values of the Delivery Failed form. */
export interface StoreDeliveryFailedFormValues {
  reason: string
}

/** The values of the Return To Parish form: the ids of the damaged items (as text) and the note. */
export interface StoreDeliveryReturnFormValues {
  damagedItemIds: string[]
  note: string
}

//#endregion

//#region Tabs

/** The sub-tabs of the Delivery tab of the office. */
export type StoreDeliverySubTab = 'queue' | 'zones' | 'report'

/** What a delivery order can be moved by: the buttons of its dialog. */
export type StoreDeliveryAction = 'pack' | 'ship' | 'outForDelivery' | 'delivered' | 'failed' | 'return'

//#endregion

//#region Delivery report

/** The query of the delivery report (days as `yyyy-MM-dd`; both empty for the last 30 days). */
export interface StoreDeliveryReportQuery {
  dateFrom?: string
  dateTo?: string
}

/** The totals of the delivery report (`GetDeliveryReport`). */
export interface StoreDeliveryReportTotals {
  ordersCount: number
  openCount: number
  deliveredCount: number
  failedCount: number
  returnedCount: number
  cancelledCount: number
  deliveredAmount: number
  deliveryFeeAmount: number
  /** The average hours from shipping to delivery of the delivered orders; null when there is none. */
  averageHoursToDeliver: number | null
  dateFrom: string
  dateTo: string
}

/** One zone of the delivery report. */
export interface StoreDeliveryReportZone {
  zoneId: number | null
  zoneName: string
  ordersCount: number
  deliveredCount: number
  failedCount: number
  returnedCount: number
  deliveryFeeAmount: number
}

/** One carrier of the delivery report. */
export interface StoreDeliveryReportCarrier {
  carrier: string | null
  shippedCount: number
  deliveredCount: number
  failedCount: number
}

/** The delivery report: the totals and the figures by zone and by carrier. */
export interface StoreDeliveryReport {
  totals: StoreDeliveryReportTotals
  zones: StoreDeliveryReportZone[]
  carriers: StoreDeliveryReportCarrier[]
}

//#endregion
