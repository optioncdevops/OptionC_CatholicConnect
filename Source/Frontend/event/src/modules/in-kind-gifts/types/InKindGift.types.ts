import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One in-kind item of an event as the list shows it (`InKindItemResult`); the received quantity and the gift count are computed by the API. */
export interface InKindItem {
  id: number
  name: string
  /** The quantity wanted; 0 means no fixed target (the page shows "-"). */
  requiredQuantity: number
  /** The sum of the quantities of the item's donor gifts. */
  receivedQuantity: number
  giftCount: number
  /** An inactive item takes no new gifts. */
  isActive: boolean
}

/** The event header every In-Kind Gifts answer carries. */
export interface InKindHeader {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the In-Kind Gifts module is switched off in the Event Settings of the event: every write is refused (409). */
  isModuleEnabled: boolean
}

/** The in-kind items of an event with the header (`InKindItem/GetInKindItems`): the whole list, at most 200, by name. */
export interface InKindItemList extends InKindHeader {
  itemCount: number
  totalReceived: number
  items: InKindItem[]
}

/** One donor gift of an item (`InKindGiftResult`). */
export interface InKindGift {
  id: number
  itemId: number
  donorName: string
  donorRole: string | null
  quantity: number
  /** The day of the gift (`yyyy-MM-dd`, a date-time with a zero time is also read). */
  giftDate: string
  createdAt: string
}

/** One page of the donor gifts of an item with the item header (`InKindItem/GetInKindGifts`). */
export interface InKindGiftPage extends PagedResult<InKindGift>, InKindHeader {
  /** The current date in the event's time zone (`yyyy-MM-dd`): the latest date a gift may carry. */
  today: string
  itemId: number
  itemName: string
  isActive: boolean
  requiredQuantity: number
  receivedQuantity: number
  totalPages: number
}

/** The query of the gift table of an item (sort `date`, `name`, `quantity`; search = start of the donor name). */
export interface InKindGiftQuery extends PageQuery {
  eventId: number
  itemId: number
}

/** The body of `InKindItem/SaveInKindItem` and `InKindItem/UpdateInKindItem`; the event and the item id travel in the query string. */
export interface InKindItemInput {
  name: string
  requiredQuantity: number
}

/** The values of the item form: the required quantity is `undefined` while empty. */
export interface InKindItemFormValues {
  name: string
  requiredQuantity?: number
}

/** The body of `InKindItem/SaveInKindGift` and `InKindItem/UpdateInKindGift`. */
export interface InKindGiftInput {
  donorName: string
  donorRole: string | null
  quantity: number
  giftDate: string
}

/** The values of the gift form: the quantity is `undefined` while empty. */
export interface InKindGiftFormValues {
  donorName: string
  donorRole: string
  quantity?: number
  giftDate: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface InKindEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface InKindEventPickQuery extends PageQuery {
  tab: 0
}
