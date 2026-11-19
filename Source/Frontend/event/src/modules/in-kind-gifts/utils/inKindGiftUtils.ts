import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt, idToText } from '@app/utilities/valueConvert'
import type {
  InKindEventPick,
  InKindEventPickQuery,
  InKindGift,
  InKindGiftFormValues,
  InKindGiftInput,
  InKindGiftQuery,
  InKindItem,
  InKindItemFormValues,
  InKindItemInput,
} from '../types/InKindGift.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const INKIND_PICK_PAGE_SIZE = 25

/** The page size of the gift table of an item. */
export const INKIND_GIFT_PAGE_SIZE = 10

const quantityFormat = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the gift table of an item from the table state (sort keys `date`, `name`, `quantity`; the API sorts by date, newest first, by default). */
export const toInKindGiftQuery = (eventId: number, itemId: number, state: TableState): InKindGiftQuery => ({
  eventId,
  itemId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toInKindEventPickQuery = (search: string): InKindEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: INKIND_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toInKindEventOptions = (items: readonly InKindEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** A quantity as the page shows it, with thousands separators (`12,500`). */
export const quantityText = (quantity: number): string => quantityFormat.format(quantity)

/** The required quantity as the page shows it: `-` when the item has no fixed target (0). */
export const requiredQuantityText = (item: InKindItem): string => (item.requiredQuantity === 0 ? '-' : quantityText(item.requiredQuantity))

/** The label of the status of an item. */
export const itemStatusLabel = (item: InKindItem): string => (item.isActive ? 'Active' : 'Inactive')

/** A new item form: nothing typed. */
export const emptyInKindItem = (): InKindItemFormValues => ({ name: '' })

/** Fills the edit form from the API item. */
export const toInKindItemFormValues = (item: InKindItem): InKindItemFormValues => ({ name: item.name, requiredQuantity: item.requiredQuantity })

/** The body of an add or an update of an item. */
export const toInKindItemInput = (values: InKindItemFormValues): InKindItemInput => ({ name: values.name.trim(), requiredQuantity: values.requiredQuantity ?? 0 })

/** A new gift form: nothing typed. */
export const emptyInKindGift = (): InKindGiftFormValues => ({ donorName: '', donorRole: '', giftDate: '' })

/** Fills the edit form from the API gift. */
export const toInKindGiftFormValues = (gift: InKindGift): InKindGiftFormValues => ({
  donorName: gift.donorName,
  donorRole: gift.donorRole ?? '',
  quantity: gift.quantity,
  giftDate: isoDatePart(gift.giftDate),
})

/** The body of an add or an update of a gift: an empty role is sent as `null`. */
export const toInKindGiftInput = (values: InKindGiftFormValues): InKindGiftInput => ({
  donorName: values.donorName.trim(),
  donorRole: emptyToUndefined(values.donorRole) ?? null,
  quantity: values.quantity ?? 0,
  giftDate: values.giftDate,
})
