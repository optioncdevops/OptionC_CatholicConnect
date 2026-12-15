import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import type { StoreDeliveryAddressFormValues, StoreDeliveryAddressInput, StoreMyDelivery } from './StoreDelivery.types'
import type { StoreReturnRow, StoreSalePaymentFormValues, StoreSalePaymentInput } from './StoreSales.types'

//#region Shop options and cart

/** What the shopping tabs need from the store (`GetShopOptions`): whether ordering is on, whether the signed-in user is a member, the hold time and the limits. */
export interface StoreShopOptions {
  orderingEnabled: boolean
  hasMemberProfile: boolean
  reservationHours: number
  pickupInstructions: string | null
  maxOpenOrders: number
  maxLinesPerOrder: number
  taxRate: number
  currency: string | null
  storeName: string
  cartLineCount: number
  openOrders: number
  /** True while the store and ordering are on and the parish delivers. */
  deliveryEnabled: boolean
  allowCashOnDelivery: boolean
  deliveryNote: string | null
  /** True while the store, ordering, online payment and the merchant account are all ready: the member may pay by card. */
  onlinePaymentAvailable: boolean
  /** True while paying at pickup is allowed (a pickup order may be paid when it is collected). */
  allowPayAtPickup: boolean
  /** How long an order that waits for its online payment is held, in minutes. */
  paymentHoldMinutes: number
}

/** One line of the cart (`GetCart`): `problem` is 0 for none, 1 when the item can no longer be ordered, 2 when there is not enough available stock. */
export interface StoreCartLine {
  cartLineId: number
  itemId: number
  itemName: string
  itemCode: string | null
  categoryName: string
  unitName: string | null
  quantity: number
  unitPrice: number
  available: number
  isOrderable: boolean
  problem: number
  lineSubtotal: number
}

/** The figures under the cart. */
export interface StoreCartTotals {
  subtotal: number
  taxRate: number
  taxAmount: number
  total: number
  lineCount: number
  problemCount: number
}

/** The cart of the signed-in member. */
export interface StoreCart {
  lines: StoreCartLine[]
  totals: StoreCartTotals
}

/** The body of `SaveCartLine`: a quantity of 0 removes the line. */
export interface StoreCartLineInput {
  itemId: number
  quantity: number
}

/** The outcome of `SaveCartLine` and `ClearCart`. */
export interface StoreCartPost {
  result: number
  lineCount: number
}

/** The body of `PlaceOrder`. */
export interface StoreOrderPlaceInput {
  notes?: string
  idempotencyKey: string
  /** 1 Pickup, 2 Delivery. */
  fulfilmentType: number
  /** 1 Pay At Handover (cash or check at pickup or on delivery), 2 Pay Online. */
  paymentMode: number
  /** Sent for a delivery only. */
  address?: StoreDeliveryAddressInput
  /** Sent only when the order is a gift for another person. */
  gift?: StoreOrderGiftInput
}

/** The gift part of `PlaceOrder`: who the gift is for and an optional message. */
export interface StoreOrderGiftInput {
  recipientName: string
  recipientEmail: string
  recipientPhone: string
  message?: string
}

/** The outcome of `PlaceOrder`. */
export interface StoreOrderPlacePost {
  result: number
  orderId: number | null
  orderNumber: string | null
  total: number | null
  expiresAt: string | null
  replayed: boolean
  failedItemId: number | null
}

/** The values of the cart form: the note of the member, Pickup or Delivery (1 or 2 as text) and the delivery address. */
export interface StoreCartFormValues extends StoreDeliveryAddressFormValues {
  notes: string
  fulfilmentType: string
  /** 1 or 2 as text: pay at pickup or on delivery, or pay online now. */
  paymentMode: string
  /** `self` (the order is for the member) or `other` (a gift for another person). */
  giftMode: string
  giftRecipientName: string
  giftRecipientEmail: string
  giftRecipientPhone: string
  giftMessage: string
}

/** The quantity of one cart line as typed (a text, so an empty box is allowed while the member types). */
export interface StoreCartQuantityFormValues {
  quantity: string
}

//#endregion

//#region Orders

/** The columns every order answer has. */
export interface StoreOrderBase {
  orderId: number
  orderNumber: string
  status: number
  statusName: string
  total: number
  currency: string | null
  /** The end of the hold; null for an order paid online (a paid order has no hold). */
  expiresAt: string | null
  createdAt: string
}

/** One row of My Orders (`GetMyOrders`). */
export interface StoreMyOrderRow extends StoreOrderBase {
  unitCount: number
  saleId: number | null
  fulfilmentType: number
  deliveryFee: number
  paymentMode: number
  paymentStatus: number
  paidAt: string | null
}

/** One row of the order queue of the office (`GetOrders`): the city and ZIP are set for a delivery order only. */
export interface StoreOrderRow extends StoreOrderBase {
  memberId: number
  memberName: string
  unitCount: number
  updatedAt: string
  fulfilmentType: number
  deliveryFee: number
  city: string | null
  zip: string | null
  paymentMode: number
  paymentStatus: number
  paidAt: string | null
  paidAmount: number
}

/** The header of an order, as the member and the office both see it. */
export interface StoreOrderHeader extends StoreOrderBase {
  fulfilmentType: number
  subtotal: number
  taxRate: number
  taxAmount: number
  deliveryFee: number
  notes: string | null
  cancelReason: string | null
  cancelSource: number | null
  saleId: number | null
  receiptNumber: string | null
  updatedAt: string
  /** True when the order is a gift for another person. */
  isGift: boolean
  giftRecipientName: string | null
  giftRecipientEmail: string | null
  giftRecipientPhone: string | null
  giftMessage: string | null
}

/** The header of My Order (`GetMyOrder`). */
export interface StoreMyOrderHeader extends StoreOrderHeader {
  storeName: string
  pickupInstructions: string | null
  canCancel: boolean
  zoneName: string | null
  paymentMode: number
  paymentStatus: number
  paidAt: string | null
  /** The end of the time to pay an order that waits for its online payment. */
  holdEndsAt: string | null
  /** True when the member may start a new payment attempt. */
  canRetry: boolean
  attemptCount: number
  /** True while a refund of this order has not reached the card yet. */
  refundPending: boolean
}

/** The header of an order for the office (`GetOrder`). */
export interface StoreOfficeOrderHeader extends StoreOrderHeader {
  memberId: number
  memberName: string
  memberPhone: string | null
  memberEmail: string | null
  updatedByName: string | null
  city: string | null
  zip: string | null
  paymentMode: number
  paymentStatus: number
  paidAt: string | null
  paidAmount: number
  refundedAmount: number
  refundPending: boolean
  attemptCount: number
  /** The latest payment attempt of the order, to open the payment detail. */
  paymentAttemptId: number | null
}

/** One line of an order; the price and the tax were saved when the order was placed. */
export interface StoreOrderLine {
  orderLineId: number
  itemId: number
  itemName: string
  itemCode: string | null
  quantity: number
  unitPrice: number
  lineSubtotal: number
  taxAmount: number
  lineTotal: number
}

/** One step of the history of an order. */
export interface StoreOrderHistory {
  historyId: number
  fromStatus: number | null
  toStatus: number
  toStatusName: string
  note: string | null
  changedAt: string
}

/** One step of the history of an order for the office: it also names who made the change. */
export interface StoreOfficeOrderHistory extends StoreOrderHistory {
  changedBy: number | null
  changedByName: string | null
}

/** One reservation held for an order. */
export interface StoreOrderReservation {
  reservationId: number
  orderLineId: number
  itemId: number
  quantity: number
  status: number
  statusName: string
  expiresAt: string | null
}

/** One order of the member with its lines and history (`GetMyOrder`). */
export interface StoreMyOrder {
  header: StoreMyOrderHeader
  lines: StoreOrderLine[]
  history: StoreOrderHistory[]
  /** The member's own address, carrier and tracking number; null for a pickup. */
  delivery: StoreMyDelivery | null
}

/** One order for the office with its lines, history and reservations (`GetOrder`). */
export interface StoreOfficeOrder {
  header: StoreOfficeOrderHeader
  lines: StoreOrderLine[]
  history: StoreOfficeOrderHistory[]
  reservations: StoreOrderReservation[]
}

/** The cards of the order queue (`GetOrderSummary`). */
export interface StoreOrderSummary {
  newCount: number
  confirmedCount: number
  packedCount: number
  readyCount: number
  completedCount: number
  cancelledCount: number
  openCount: number
  expiringSoonCount: number
  shippedCount: number
  outForDeliveryCount: number
  deliveredCount: number
  deliveryFailedCount: number
  returnedCount: number
}

/** The query of My Orders. */
export interface StoreMyOrderQuery extends PageQuery {
  orderStatus?: number
}

/** The query of the order queue and its export. */
export interface StoreOrderQuery extends PageQuery {
  orderStatus?: number
  dateFrom?: string
  dateTo?: string
  memberId?: number
  expiringHours?: number
}

/** The values of the filters of the order queue (numbers and dates as text). */
export interface StoreOrderFilters {
  orderStatus: string
  dateFrom: string
  dateTo: string
  expiring: boolean
}

/** The body of `ChangeOrderStatus`: 2 Confirmed, 3 Packed or 4 Ready For Pickup. */
export interface StoreOrderStatusInput {
  orderId: number
  toStatus: number
  note?: string
}

/** The body of `CompleteOrder`: the payments taken at pickup. */
export interface StoreOrderCompleteInput {
  orderId: number
  idempotencyKey: string
  notes?: string
  payments: StoreSalePaymentInput[]
}

/** The body of `CancelOrder`. */
export interface StoreOrderCancelInput {
  orderId: number
  reason: string
}

/** The body of `ExtendOrder`: the hours added to the end of the hold of an open order. */
export interface StoreOrderExtendInput {
  orderId: number
  hours: number
}

/** The values of the Extend Hold form (hours as text). */
export interface StoreOrderExtendFormValues {
  hours: string
}

/** The body of `CancelMyOrder`. */
export interface StoreMyOrderCancelInput {
  orderId: number
  reason?: string
}

/** The outcome of `ChangeOrderStatus`, `CancelOrder`, `CancelMyOrder` and `ExtendOrder`. */
export interface StoreOrderChangePost {
  result: number
  orderId: number | null
  orderNumber: string | null
  memberId: number | null
  memberUserId: number | null
  status: number | null
  expiresAt?: string | null
}

/** The outcome of `CompleteOrder`. */
export interface StoreOrderCompletePost {
  result: number
  orderId: number | null
  saleId: number | null
  receiptNumber: string | null
  total: number | null
  changeDue: number | null
  replayed: boolean
  failedItemId: number | null
  orderNumber: string | null
}

/** The values of the Complete Order form: the payments taken and a note. */
export interface StoreOrderCompleteFormValues {
  notes: string
  payments: StoreSalePaymentFormValues[]
}

/** The values of the Cancel Order form. */
export interface StoreOrderCancelFormValues {
  reason: string
}

//#endregion

//#region Order settings

/** The order settings of the parish (`GetOrderSettings`). */
export interface StoreOrderSetting {
  orderingEnabled: boolean
  reservationHours: number
  maxOpenOrdersPerMember: number
  maxLinesPerOrder: number
  pickupInstructions: string | null
  updatedAt: string | null
  deliveryEnabled: boolean
  allowCashOnDelivery: boolean
  deliveryNote: string | null
}

/** The body of `SaveOrderSettings`: `allowCashOnDelivery` is required whenever `deliveryEnabled` is sent. */
export interface StoreOrderSettingInput {
  orderingEnabled: boolean
  reservationHours: number
  maxOpenOrdersPerMember: number
  maxLinesPerOrder: number
  pickupInstructions?: string
  deliveryEnabled: boolean
  allowCashOnDelivery: boolean
  deliveryNote?: string
}

/** The values of the Order Settings form (numbers as text). */
export interface StoreOrderSettingFormValues {
  orderingEnabled: boolean
  reservationHours: string
  maxOpenOrdersPerMember: string
  maxLinesPerOrder: string
  pickupInstructions: string
  deliveryEnabled: boolean
  allowCashOnDelivery: boolean
  deliveryNote: string
}

//#endregion

//#region Member receipts and returns

/** One row of My Receipts (`GetMyReceipts`). */
export interface StoreMyReceiptRow {
  saleId: number
  receiptNumber: string
  saleDate: string
  total: number
  currency: string | null
  status: number
  orderId: number | null
  orderNumber: string | null
  itemCount: number
  createdAt: string
}

/** The query of My Receipts. */
export type StoreMyReceiptQuery = PageQuery

/** The query of My Returns. */
export type StoreMyReturnQuery = PageQuery

/** One row of My Returns (`GetMyReturns`): the same row as the returns list of the office. */
export type StoreMyReturnRow = StoreReturnRow

/** One page of any member list. */
export type StoreMemberPage<T> = PagedResult<T>

//#endregion

//#region Tabs

/** The tabs of the shopping area. */
export type StoreShopTab = 'shop' | 'cart' | 'orders' | 'receipts' | 'returns'

/** What a member's receipt print page and receipt dialog read (`location.state`): the sale and whether it is read through the member's own endpoint. */
export interface StoreMyReceiptOpen {
  mine: boolean
}

//#endregion

/** The order the packing slip print page prints (`location.state`). */
export interface StorePackingSlipState {
  orderId: number
  /** The page to go back to. */
  backTo: string
  /** The tab of the store page to open on Back. */
  backTab: string | undefined
}
