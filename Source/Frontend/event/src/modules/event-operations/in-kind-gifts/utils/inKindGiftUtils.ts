import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type {
  InKindGift,
  InKindGiftFormValues,
  InKindGiftInput,
  InKindGiftQuery,
  InKindItem,
  InKindItemFormValues,
  InKindItemInput,
} from '../types/InKindGift.types'

/** The page size of the gift table of an item. */
export const INKIND_GIFT_PAGE_SIZE = 10

const quantityFormat = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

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

/** A quantity as the page shows it, with thousands separators (`12,500`). */
export const quantityText = (quantity: number): string => quantityFormat.format(quantity)

/** The required quantity as the page shows it: `-` when the item has no fixed target (0). */
export const requiredQuantityText = (item: InKindItem): string => (item.requiredQuantity === 0 ? '-' : quantityText(item.requiredQuantity))

/** The label of the status of an item: Inactive, else Fulfilled (received at least the required quantity), Partially Received (some, not all) or Active (nothing received yet or no target). */
export const itemStatusLabel = (item: InKindItem): string => {
  if (!item.isActive) return 'Inactive'
  if (item.requiredQuantity > 0 && item.receivedQuantity >= item.requiredQuantity) return 'Fulfilled'
  if (item.requiredQuantity > 0 && item.receivedQuantity > 0) return 'Partially Received'
  return 'Active'
}

/** The badge tone of the status of an item. */
export const itemStatusTone = (item: InKindItem): 'success' | 'warning' | 'neutral' => {
  const label = itemStatusLabel(item)
  return label === 'Inactive' ? 'neutral' : label === 'Partially Received' ? 'warning' : 'success'
}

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
