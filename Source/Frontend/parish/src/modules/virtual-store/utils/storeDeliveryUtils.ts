import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StoreDeliveryAction, StoreDeliveryDeliveredInput, StoreDeliveryFailedFormValues, StoreDeliveryFailedInput, StoreDeliveryFilters,
  StoreDeliveryQuery, StoreDeliveryReturnFormValues, StoreDeliveryReturnInput, StoreDeliveryShipFormValues, StoreDeliveryShipInput, StoreDeliverySubTab, StoreDeliveryZone,
  StoreDeliveryZoneFormValues, StoreDeliveryZoneQuery, StoreDeliveryZoneSaveInput, StoreMyDelivery,
} from '../types/StoreDelivery.types'
import type { StoreOrderCompleteFormValues } from '../types/StoreOrders.types'
import { STORE_PAYMENT_METHOD } from '../validators/StoreSales.validator'
import { STORE_FULFILMENT, STORE_ORDER_STATUS } from '../validators/StoreOrders.validator'
import { STORE_ORDER_STATUS_VIEW } from './storeOrdersUtils'

//#region Constants

/** The route the delivery screens use: the rights row of the delivery feature (125). */
export const STORE_DELIVERY_PATHS = Object.freeze({ rights: '/virtual-store/delivery' } as const)

/** The sub-tabs of the Delivery tab of the office, in order. */
export const STORE_DELIVERY_TABS: readonly { key: StoreDeliverySubTab; id: string; label: string }[] = Object.freeze([
  { key: 'queue', id: 'tabStoreDeliveryQueue', label: 'Delivery Queue' },
  { key: 'zones', id: 'tabStoreDeliveryZones', label: 'Delivery Zones' },
])

/** Pickup or Delivery, as the radio group of the cart shows them. */
export const STORE_FULFILMENT_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: String(STORE_FULFILMENT.pickup), label: 'Pickup' },
  { value: String(STORE_FULFILMENT.delivery), label: 'Delivery' },
])

/** The words of the two ways an order is handed over. */
export const STORE_FULFILMENT_LABEL: Record<number, string> = {
  [STORE_FULFILMENT.pickup]: 'Pickup',
  [STORE_FULFILMENT.delivery]: 'Delivery',
}

/** The statuses a delivery order goes through (the pickup-only statuses 4 and 5 never happen to it), for the filter of the delivery queue. */
export const STORE_DELIVERY_STATUS_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  [STORE_ORDER_STATUS.new, STORE_ORDER_STATUS.confirmed, STORE_ORDER_STATUS.packed, STORE_ORDER_STATUS.shipped, STORE_ORDER_STATUS.outForDelivery, STORE_ORDER_STATUS.delivered, STORE_ORDER_STATUS.deliveryFailed, STORE_ORDER_STATUS.returned, STORE_ORDER_STATUS.cancelled]
    .map((status) => ({ value: String(status), label: STORE_ORDER_STATUS_VIEW[status]?.label ?? '' })),
)

/** The steps the member follows in My Orders, in order (a failed or returned delivery shows its status badge instead). */
export const STORE_DELIVERY_PROGRESS: readonly { status: number; label: string }[] = Object.freeze([
  { status: STORE_ORDER_STATUS.new, label: 'Order Placed' },
  { status: STORE_ORDER_STATUS.packed, label: 'Packed' },
  { status: STORE_ORDER_STATUS.shipped, label: 'Shipped' },
  { status: STORE_ORDER_STATUS.outForDelivery, label: 'Out For Delivery' },
  { status: STORE_ORDER_STATUS.delivered, label: 'Delivered' },
])

/** The payment methods the office can record when it hands a delivery over: cash or check. */
export const STORE_DELIVERY_PAYMENT_METHOD_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: String(STORE_PAYMENT_METHOD.cash), label: 'Cash' },
  { value: String(STORE_PAYMENT_METHOD.check), label: 'Check' },
])

/** The buttons of a delivery order's dialog for each status. */
const DELIVERY_ACTIONS: Record<number, readonly StoreDeliveryAction[]> = {
  [STORE_ORDER_STATUS.new]: ['pack'],
  [STORE_ORDER_STATUS.confirmed]: ['pack'],
  [STORE_ORDER_STATUS.packed]: ['ship'],
  [STORE_ORDER_STATUS.shipped]: ['outForDelivery', 'delivered', 'failed'],
  [STORE_ORDER_STATUS.outForDelivery]: ['delivered', 'failed'],
  [STORE_ORDER_STATUS.deliveryFailed]: ['outForDelivery', 'return'],
}

//#endregion

//#region Status

/** The steps the office can take next on a delivery order of this status. */
export const deliveryActionsFor = (status: number): readonly StoreDeliveryAction[] => DELIVERY_ACTIONS[status] ?? []

/** The zero-based step of the member's progress line for each status (a failed delivery has reached Shipped; a cancelled or returned order has no progress line). */
const PROGRESS_INDEX: Record<number, number> = {
  [STORE_ORDER_STATUS.new]: 0,
  [STORE_ORDER_STATUS.confirmed]: 0,
  [STORE_ORDER_STATUS.packed]: 1,
  [STORE_ORDER_STATUS.shipped]: 2,
  [STORE_ORDER_STATUS.deliveryFailed]: 2,
  [STORE_ORDER_STATUS.outForDelivery]: 3,
  [STORE_ORDER_STATUS.delivered]: 4,
}

/** The step of the progress line a status is at, or -1 when the order has none (cancelled, returned to the parish, or a pickup status). */
export const deliveryProgressIndex = (status: number): number => PROGRESS_INDEX[status] ?? -1

/** The address on one line: the lines, the city, the state and the ZIP code. */
export const deliveryAddressText = (address: Pick<StoreMyDelivery, 'addressLine1' | 'addressLine2' | 'city' | 'state' | 'zip'>): string =>
  joinFilled([address.addressLine1, address.addressLine2, address.city, joinFilled([address.state, address.zip], ' ')])

/** The city and the ZIP code of a delivery row, as the office list shows them (never the full address). */
export const deliveryPlaceText = (city: string | null | undefined, zip: string | null | undefined): string => joinFilled([city, zip], ' ')

//#endregion

//#region Queries

/** The page query of a delivery list: the table state (the API's default order until a column is chosen). */
const pageQueryOf = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** No filter on the delivery queue. */
export const emptyStoreDeliveryFilters = (): StoreDeliveryFilters => ({ orderStatus: '', zoneId: '', dateFrom: '', dateTo: '' })

/** The query of the delivery queue. */
export const toDeliveryQuery = (filters: StoreDeliveryFilters, state: TableState): StoreDeliveryQuery => ({
  ...pageQueryOf(state),
  orderStatus: toPositiveInt(filters.orderStatus),
  zoneId: toPositiveInt(filters.zoneId),
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

/** The query of the zones list. */
export const toDeliveryZoneQuery = (state: TableState): StoreDeliveryZoneQuery => pageQueryOf(state)

/** The query that fills the zone filter of the queue: every zone by name (a short reference list; the API's page limit is 100). */
export const deliveryZoneOptionsQuery = (): StoreDeliveryZoneQuery => ({ pageNumber: 1, pageSize: 100, sortBy: 'name' })

//#endregion

//#region Form values and bodies

/** The empty Delivery Zone form: active, no fee typed yet. */
export const emptyStoreDeliveryZone = (): StoreDeliveryZoneFormValues => ({ name: '', zipPrefixes: '', fee: '', freeAbove: '', isActive: true })

/** The Delivery Zone form for a zone read from the API. */
export const toDeliveryZoneFormValues = (zone: StoreDeliveryZone): StoreDeliveryZoneFormValues => ({
  name: zone.name,
  zipPrefixes: zone.zipPrefixes,
  fee: String(zone.fee),
  freeAbove: zone.freeAbove === null ? '' : String(zone.freeAbove),
  isActive: zone.isActive,
})

/** The body of `SaveDeliveryZone`. */
export const toDeliveryZoneInput = (v: StoreDeliveryZoneFormValues, zoneId: number | undefined): StoreDeliveryZoneSaveInput => ({
  zoneId: zoneId ?? null,
  name: v.name.trim(),
  zipPrefixes: v.zipPrefixes.trim(),
  fee: toNumberOrUndefined(v.fee) ?? 0,
  freeAbove: toNumberOrUndefined(v.freeAbove) ?? null,
  isActive: v.isActive,
})

/** The empty Ship form. */
export const emptyStoreDeliveryShip = (): StoreDeliveryShipFormValues => ({ carrier: '', trackingNumber: '', note: '' })

/** The body of `ShipDelivery`. */
export const toDeliveryShipInput = (orderId: number, v: StoreDeliveryShipFormValues): StoreDeliveryShipInput => ({
  orderId,
  carrier: v.carrier.trim(),
  trackingNumber: emptyToUndefined(v.trackingNumber),
  note: emptyToUndefined(v.note),
})

/** The empty Delivery Failed form. */
export const emptyStoreDeliveryFailed = (): StoreDeliveryFailedFormValues => ({ reason: '' })

/** The body of `MarkDeliveryFailed`. */
export const toDeliveryFailedInput = (orderId: number, v: StoreDeliveryFailedFormValues): StoreDeliveryFailedInput => ({ orderId, reason: v.reason.trim() })

/** The empty Return To Parish form: nothing damaged. */
export const emptyStoreDeliveryReturn = (): StoreDeliveryReturnFormValues => ({ damagedItemIds: [], note: '' })

/** The body of `ReturnDeliveryToParish`. */
export const toDeliveryReturnInput = (orderId: number, v: StoreDeliveryReturnFormValues): StoreDeliveryReturnInput => ({
  orderId,
  damagedItemIds: v.damagedItemIds.map((id) => toPositiveInt(id) ?? 0).filter((id) => id > 0),
  note: emptyToUndefined(v.note),
})

/** The body of `MarkDelivered`: the same payments as Complete Order. */
export const toDeliveredInput = (orderId: number, v: StoreOrderCompleteFormValues, idempotencyKey: string): StoreDeliveryDeliveredInput => ({
  orderId,
  idempotencyKey,
  notes: emptyToUndefined(v.notes),
  payments: v.payments.map((payment) => ({ method: toPositiveInt(payment.method) ?? 0, amount: toNumberOrUndefined(payment.amount) ?? 0, reference: emptyToUndefined(payment.reference) })),
})

//#endregion
