import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { OrderEventPick, OrderEventPickQuery, OrderQuery } from '../types/Order.types'
import { ORDER_STATUS } from '../validators/Order.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const ORDER_PICK_PAGE_SIZE = 25

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the orders list of an event. */
export const orderListPath = (eventId: number): string => `/orders?eventId=${String(eventId)}#sectionOrders`

/** The query of the orders list from the event and the table state (sort keys `createdAt`, `buyer`, `amount`). */
export const toOrderQuery = (eventId: number | undefined, state: TableState): OrderQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toOrderEventPickQuery = (search: string): OrderEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: ORDER_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toOrderEventOptions = (items: readonly OrderEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The badge tone of a booking status: Confirmed green, Cancelled red, anything else neutral. */
export const statusTone = (status: number): BadgeTone => {
  if (status === ORDER_STATUS.confirmed) return 'success'
  if (status === ORDER_STATUS.cancelled) return 'danger'
  return 'neutral'
}

/** The name of a booking status as the grid shows it. */
export const statusLabel = (status: number): string => {
  if (status === ORDER_STATUS.pendingPayment) return 'Pending Payment'
  if (status === ORDER_STATUS.confirmed) return 'Confirmed'
  if (status === ORDER_STATUS.cancelled) return 'Cancelled'
  return ''
}
