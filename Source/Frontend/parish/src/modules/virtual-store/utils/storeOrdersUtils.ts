import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { StoreDeliveryAddressFormValues, StoreDeliveryAddressInput } from '../types/StoreDelivery.types'
import type {
  StoreCartFormValues, StoreMyOrderCancelInput, StoreMyOrderQuery, StoreMyReceiptQuery, StoreMyReturnQuery, StoreOrderCancelFormValues, StoreOrderCancelInput, StoreOrderCompleteFormValues, StoreOrderExtendFormValues, StoreOrderExtendInput,
  StoreOrderCompleteInput, StoreOrderFilters, StoreOrderPlaceInput, StoreOrderQuery, StoreOrderSetting, StoreOrderSettingFormValues,
  StoreOrderSettingInput, StoreOrderStatusInput, StorePackingSlipState, StoreShopTab,
} from '../types/StoreOrders.types'
import { STORE_GIFT_MODE } from '../validators/StoreDelivery.validator'
import { STORE_FULFILMENT, STORE_ORDER_STATUS } from '../validators/StoreOrders.validator'

//#region Constants

/** The routes the order screens use: the rights rows of the shopping area (feature 124) and of the order queue (feature 123). */
export const STORE_ORDER_PATHS = Object.freeze({ shopRights: '/virtual-store/shop', ordersRights: '/virtual-store/orders', packingSlip: '/store-packing-slip-print' } as const)

/** The tabs of the shopping area of a member, in order. */
export const STORE_SHOP_TABS: readonly { key: StoreShopTab; id: string; label: string }[] = Object.freeze([
  { key: 'shop', id: 'tabStoreShopShop', label: 'Shop' },
  { key: 'cart', id: 'tabStoreShopCart', label: 'My Cart' },
  { key: 'orders', id: 'tabStoreShopOrders', label: 'My Orders' },
  { key: 'receipts', id: 'tabStoreShopReceipts', label: 'My Receipts' },
  { key: 'returns', id: 'tabStoreShopReturns', label: 'My Returns' },
])

/** The label and tone of the status of an order. */
export const STORE_ORDER_STATUS_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_ORDER_STATUS.new]: { label: 'New', tone: 'info' },
  [STORE_ORDER_STATUS.confirmed]: { label: 'New', tone: 'info' },
  [STORE_ORDER_STATUS.packed]: { label: 'Packed', tone: 'primary' },
  [STORE_ORDER_STATUS.ready]: { label: 'Ready For Pickup', tone: 'gold' },
  [STORE_ORDER_STATUS.completed]: { label: 'Completed', tone: 'success' },
  [STORE_ORDER_STATUS.cancelled]: { label: 'Cancelled', tone: 'neutral' },
  [STORE_ORDER_STATUS.shipped]: { label: 'Shipped', tone: 'primary' },
  [STORE_ORDER_STATUS.outForDelivery]: { label: 'Out For Delivery', tone: 'gold' },
  [STORE_ORDER_STATUS.delivered]: { label: 'Delivered', tone: 'success' },
  [STORE_ORDER_STATUS.deliveryFailed]: { label: 'Delivery Failed', tone: 'danger' },
  [STORE_ORDER_STATUS.returned]: { label: 'Returned To Parish', tone: 'warning' },
  [STORE_ORDER_STATUS.awaitingPayment]: { label: 'Awaiting Payment', tone: 'warning' },
}

/** The statuses an order list can be filtered by, in the order an order goes through them. Confirmed is shown as New (one status for the member and the office), so it has no entry of its own. */
export const STORE_ORDER_STATUS_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  [STORE_ORDER_STATUS.new, STORE_ORDER_STATUS.awaitingPayment, STORE_ORDER_STATUS.packed, STORE_ORDER_STATUS.ready, STORE_ORDER_STATUS.shipped, STORE_ORDER_STATUS.outForDelivery, STORE_ORDER_STATUS.delivered, STORE_ORDER_STATUS.completed, STORE_ORDER_STATUS.deliveryFailed, STORE_ORDER_STATUS.returned, STORE_ORDER_STATUS.cancelled]
    .map((status) => ({ value: String(status), label: STORE_ORDER_STATUS_VIEW[status]?.label ?? '' })),
)

/** The statuses of the office grid: the same list without Awaiting Payment (an order appears for the office once the member has paid). */
export const STORE_STAFF_ORDER_STATUS_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  STORE_ORDER_STATUS_OPTIONS.filter((option) => option.value !== String(STORE_ORDER_STATUS.awaitingPayment)),
)
/** The steps the office can move an open order to (the order moves forward only; Complete Order and Cancel Order have their own buttons). */
export const STORE_ORDER_NEXT_STEPS: readonly { toStatus: number; id: string; label: string }[] = Object.freeze([
  { toStatus: STORE_ORDER_STATUS.confirmed, id: 'btnConfirmOrder', label: 'Confirm Order' },
  { toStatus: STORE_ORDER_STATUS.packed, id: 'btnMarkOrderPacked', label: 'Mark Packed' },
  { toStatus: STORE_ORDER_STATUS.ready, id: 'btnMarkOrderReady', label: 'Mark Ready For Pickup' },
])

/** The name of the exported file. */
export const STORE_ORDERS_EXPORT_FILE = 'virtual-store-orders.xlsx'

/** The hours of the Expiring Soon filter (the card of the queue counts the orders that expire within a day). */
export const STORE_ORDER_EXPIRING_HOURS = 24

//#endregion

//#region State

/** The tab of the shopping area that `location.state` asks for (`{ tab }`), or `undefined`. */
export const storeShopTabFrom = (state: unknown): StoreShopTab | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  const { tab } = state
  return tab === 'shop' || tab === 'cart' || tab === 'orders' || tab === 'receipts' || tab === 'returns' ? tab : undefined
}

//#endregion

//#region Status

/** True while the order is open: it can still be cancelled, extended or moved on (an order awaiting its online payment is open too). */
export const isOpenOrder = (status: number): boolean => (status >= STORE_ORDER_STATUS.new && status <= STORE_ORDER_STATUS.ready) || status === STORE_ORDER_STATUS.awaitingPayment

/** True while the order waits for its online payment: it holds stock for the hold time and has no pickup or delivery step yet. */
export const isAwaitingPayment = (status: number): boolean => status === STORE_ORDER_STATUS.awaitingPayment

/** The end of the hold as text for a list or a dialog, or `-` when the order is not open or has no hold (an order paid online has none: the API sends null). */
export const heldUntilText = (status: number, expiresAt: string | null): string => (isOpenOrder(status) && expiresAt !== null ? formatUtcDateTime(expiresAt) : '-')

/** True for an order that is delivered to the member (its steps are the delivery steps of the Delivery tab). */
export const isDeliveryOrder = (fulfilmentType: number): boolean => fulfilmentType === STORE_FULFILMENT.delivery

/** The pickup steps still ahead of an order, for the buttons of its dialog (a delivery order has none: the API refuses them). */
export const nextOrderSteps = (status: number, fulfilmentType: number) => (isDeliveryOrder(fulfilmentType) ? [] : STORE_ORDER_NEXT_STEPS.filter((step) => step.toStatus > status && isOpenOrder(status)))

/** True when a pickup order can be completed (paid and handed over): from Confirmed up to Ready For Pickup. A delivery order is paid when it is delivered. */
export const canCompleteOrder = (status: number, fulfilmentType: number): boolean => !isDeliveryOrder(fulfilmentType) && status >= STORE_ORDER_STATUS.confirmed && status <= STORE_ORDER_STATUS.ready

//#endregion

//#region Queries

/** The page query of a member list: the table state (newest first until a column is chosen: the API's default). */
const pageQueryOf = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

export const toMyOrderQuery = (orderStatus: string, state: TableState): StoreMyOrderQuery => ({ ...pageQueryOf(state), orderStatus: toPositiveInt(orderStatus) })

export const toMyReceiptQuery = (state: TableState): StoreMyReceiptQuery => pageQueryOf(state)

export const toMyReturnQuery = (state: TableState): StoreMyReturnQuery => pageQueryOf(state)

/** No filter on the order queue. */
export const emptyStoreOrderFilters = (): StoreOrderFilters => ({ orderStatus: '', dateFrom: '', dateTo: '', expiring: false })

/** The query of the order queue and its export. */
export const toOrderQuery = (filters: StoreOrderFilters, state: TableState): StoreOrderQuery => ({
  ...pageQueryOf(state),
  orderStatus: toPositiveInt(filters.orderStatus),
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
  expiringHours: filters.expiring ? STORE_ORDER_EXPIRING_HOURS : undefined,
})

//#endregion

//#region Form values and bodies

/** The empty delivery address. */
export const emptyStoreDeliveryAddress = (): StoreDeliveryAddressFormValues => ({ recipientName: '', phone: '', addressLine1: '', addressLine2: '', city: '', state: '', zip: '', instructions: '' })

/** The address of `PlaceOrder`. */
export const toDeliveryAddressInput = (v: StoreDeliveryAddressFormValues): StoreDeliveryAddressInput => ({
  recipientName: v.recipientName.trim(),
  phone: v.phone.trim(),
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  state: v.state.trim(),
  zip: v.zip.trim(),
  instructions: emptyToUndefined(v.instructions),
})

/** The empty cart form: a pickup, no note, no address. */
export const emptyStoreCartForm = (): StoreCartFormValues => ({ notes: '', fulfilmentType: String(STORE_FULFILMENT.pickup), paymentMode: '', giftMode: STORE_GIFT_MODE.self, giftRecipientName: '', giftRecipientEmail: '', giftRecipientPhone: '', giftMessage: '', ...emptyStoreDeliveryAddress() })

/** The body of `PlaceOrder`: the payment mode chosen (1 at hand-over, 2 online); the address goes only with a delivery. */
export const toPlaceOrderInput = (v: StoreCartFormValues, idempotencyKey: string, paymentMode: number): StoreOrderPlaceInput => {
  const delivery = v.fulfilmentType === String(STORE_FULFILMENT.delivery)
  const gift = v.giftMode === STORE_GIFT_MODE.other ? { recipientName: v.giftRecipientName.trim(), recipientEmail: v.giftRecipientEmail.trim(), recipientPhone: v.giftRecipientPhone.trim(), message: emptyToUndefined(v.giftMessage) } : undefined
  return { notes: emptyToUndefined(v.notes), idempotencyKey, fulfilmentType: delivery ? STORE_FULFILMENT.delivery : STORE_FULFILMENT.pickup, paymentMode, address: delivery ? toDeliveryAddressInput(v) : undefined, gift }
}

/** The body of `CancelMyOrder` (the reason is optional for a member). */
export const toMyOrderCancelInput = (orderId: number, v: StoreOrderCancelFormValues): StoreMyOrderCancelInput => ({ orderId, reason: emptyToUndefined(v.reason) })

/** The body of `CancelOrder`. */
export const toOrderCancelInput = (orderId: number, v: StoreOrderCancelFormValues): StoreOrderCancelInput => ({ orderId, reason: v.reason })

/** The body of `ExtendOrder` (the hours were checked by the form: a whole number from 1 to 720). */
export const toOrderExtendInput = (orderId: number, v: StoreOrderExtendFormValues): StoreOrderExtendInput => ({ orderId, hours: Number(v.hours) })

/** The body of `ChangeOrderStatus`. */
export const toOrderStatusInput = (orderId: number, toStatus: number): StoreOrderStatusInput => ({ orderId, toStatus })

/** The body of `CompleteOrder`. */
export const toOrderCompleteInput = (orderId: number, v: StoreOrderCompleteFormValues, idempotencyKey: string): StoreOrderCompleteInput => ({
  orderId,
  idempotencyKey,
  notes: emptyToUndefined(v.notes),
  payments: v.payments.map((payment) => ({ method: toPositiveInt(payment.method) ?? 0, amount: toNumberOrUndefined(payment.amount) ?? 0, reference: emptyToUndefined(payment.reference) })),
})

/** The Order Settings form for a setting read from the API. */
export const toOrderSettingFormValues = (setting: StoreOrderSetting): StoreOrderSettingFormValues => ({
  orderingEnabled: setting.orderingEnabled,
  reservationHours: intToText(setting.reservationHours),
  maxOpenOrdersPerMember: intToText(setting.maxOpenOrdersPerMember),
  maxLinesPerOrder: intToText(setting.maxLinesPerOrder),
  pickupInstructions: setting.pickupInstructions ?? '',
  deliveryEnabled: setting.deliveryEnabled,
  allowCashOnDelivery: setting.allowCashOnDelivery,
  deliveryNote: setting.deliveryNote ?? '',
})

/** The Order Settings form before the settings are read: ordering off and the defaults of the store. */
export const emptyStoreOrderSetting = (): StoreOrderSettingFormValues => ({ orderingEnabled: false, reservationHours: '48', maxOpenOrdersPerMember: '5', maxLinesPerOrder: '30', pickupInstructions: '', deliveryEnabled: false, allowCashOnDelivery: false, deliveryNote: '' })

/** The body of `SaveOrderSettings`. */
export const toOrderSettingInput = (v: StoreOrderSettingFormValues): StoreOrderSettingInput => ({
  orderingEnabled: v.orderingEnabled,
  reservationHours: toPositiveInt(v.reservationHours) ?? 0,
  maxOpenOrdersPerMember: toPositiveInt(v.maxOpenOrdersPerMember) ?? 0,
  maxLinesPerOrder: toPositiveInt(v.maxLinesPerOrder) ?? 0,
  pickupInstructions: emptyToUndefined(v.pickupInstructions),
  deliveryEnabled: v.deliveryEnabled,
  allowCashOnDelivery: false,
  deliveryNote: emptyToUndefined(v.deliveryNote),
})

//#endregion

/** The order the packing slip print page received in `location.state`, or `undefined`. */
export const storePackingSlipStateFrom = (state: unknown): StorePackingSlipState | undefined => {
  if (typeof state !== 'object' || state === null || !('orderId' in state) || typeof state.orderId !== 'number' || !('backTo' in state) || typeof state.backTo !== 'string') return undefined
  return { orderId: state.orderId, backTo: state.backTo, backTab: 'backTab' in state && typeof state.backTab === 'string' ? state.backTab : undefined }
}
