import { format, getISODay, parse } from 'date-fns'
import type { TableState } from '@app/components/dataTable'
import { CircleCheck, CircleX, TriangleAlert, type AppIconComponent } from '@app/components/icons/fontAwesome'
import type { BadgeTone } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { formatDateTime, isoDatePart, toApiTime, toInputTime } from '@app/utilities/dateFormat'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StoreCatalogBanner, StoreCatalogCategory, StoreCatalogQuery, StoreCategory, StoreCategoryFormValues, StoreCategoryInput, StoreChartDatum, StoreUnit, StoreUnitFormValues, StoreUnitInput, StoreHour, StoreHourFormValues, StoreItem, StoreItemFormValues,
  StoreItemInput, StoreItemPrint, StoreItemPrintState, StoreItemQuantitiesInput, StoreItemQuantityInput, StoreItemQuery, StoreItemRow, StoreLookup, StoreOverview, StoreQuantityFormValues,
  StoreQuantityGridFormValues, StoreReportHeader, StoreSetting, StoreSettingFormValues, StoreSettingInput, StoreStockFilters,
} from '../types/VirtualStore.types'
import { STORE_AVAILABILITY, STORE_PUBLISH_STATUS, STORE_QUANTITY_MODE } from '../validators/VirtualStore.validator'

//#region Constants

/** The weekdays by their number in `Parish.StoreHour`: 1 Monday to 7 Sunday. */
export const STORE_WEEKDAYS: readonly string[] = Object.freeze(['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'])

/** The short weekday names by their number in `Parish.StoreHour` (1 Monday to 7 Sunday). */
export const STORE_WEEKDAYS_SHORT: readonly string[] = Object.freeze(['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'])

/** The words, tone and icon of each availability: the status is always text and an icon, never colour alone. A shelf item that is in stock reads "In Stock", as on the pages. */
export const STORE_AVAILABILITY_VIEW: Record<number, { label: string; tone: BadgeTone; icon: AppIconComponent }> = {
  [STORE_AVAILABILITY.available]: { label: 'In Stock', tone: 'success', icon: CircleCheck },
  [STORE_AVAILABILITY.lowStock]: { label: 'Low Stock', tone: 'warning', icon: TriangleAlert },
  [STORE_AVAILABILITY.outOfStock]: { label: 'Out Of Stock', tone: 'neutral', icon: CircleX },
}

/** The words and tone of each publish status. */
export const STORE_PUBLISH_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_PUBLISH_STATUS.draft]: { label: 'Draft', tone: 'info' },
  [STORE_PUBLISH_STATUS.published]: { label: 'Published', tone: 'success' },
  [STORE_PUBLISH_STATUS.unpublished]: { label: 'Unpublished', tone: 'warning' },
  [STORE_PUBLISH_STATUS.archived]: { label: 'Archived', tone: 'neutral' },
}

/** The ways to sort the catalogue, as the select shows them. */
export const STORE_CATALOG_SORT_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: 'newest', label: 'Newest' },
  { value: 'name', label: 'Name' },
  { value: 'recent', label: 'Recently Updated' },
  { value: 'featured', label: 'Featured First' },
])

/** The items of a page of the Master Stock Update tab (the API takes at most 200 quantities in one save). */
export const STORE_STOCK_PAGE_SIZE = 50

/** The two ways to change a quantity. */
export const STORE_QUANTITY_MODE_OPTIONS: readonly { value: string; label: string }[] = Object.freeze([
  { value: STORE_QUANTITY_MODE.set, label: 'Set A New Quantity' },
  { value: STORE_QUANTITY_MODE.adjust, label: 'Add Or Subtract An Amount' },
])

/** The items of a page of the catalogue. */
export const STORE_CATALOG_PAGE_SIZE = 24

/** The page the print page goes back to, and the path of the list. */
export const STORE_PATHS = Object.freeze({ list: '/virtual-store', itemDetails: '/store-item-details', print: '/store-item-print', announcement: '/add-announcement', settings: '/store-settings', settingsRights: '/store-settings' } as const)

//#endregion

//#region State and queries

/** The id the edit and details pages received in `location.state` (`{ id }`), or `undefined`. */
export const storeIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** Where the Shop was left (category, sort, page, search and layout), as it gave it to the item it opened; the first view of the Shop when there is none. */
export const storeShopStateFrom = (state: unknown): StoreShopState => {
  const shop = typeof state === 'object' && state !== null && 'shop' in state ? state.shop : undefined
  return typeof shop === 'object' && shop !== null && 'filters' in shop ? (shop as StoreShopState) : { filters: emptyStoreCatalogFilters(), searchText: '', view: 'grid' }
}

/** The list to print and the page to go back to that the print page received in `location.state`, or `undefined`. */
export const storePrintStateFrom = (state: unknown): StoreItemPrintState | undefined => {
  if (typeof state !== 'object' || state === null || !('query' in state) || !('backTo' in state) || typeof state.backTo !== 'string') return undefined
  const { query } = state
  if (typeof query !== 'object' || query === null || !('pageNumber' in query)) return undefined
  return state as StoreItemPrintState
}

/** The filters of the Items grid: ids as text (`''` for all), and two switches. */
export interface StoreItemFilters {
  categoryId: string
  availabilityId: string
  publishStatus: string
  featuredOnly: boolean
  staleOnly: boolean
}

/** No filter. */
export const emptyStoreItemFilters = (): StoreItemFilters => ({ categoryId: '', availabilityId: '', publishStatus: '', featuredOnly: false, staleOnly: false })

/** The query of the Items grid: the table state and the filters. */
export const toStoreItemQuery = (filters: StoreItemFilters, state: TableState): StoreItemQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  availabilityId: toPositiveInt(filters.availabilityId),
  publishStatus: toPositiveInt(filters.publishStatus),
  featuredOnly: filters.featuredOnly ? true : undefined,
  staleOnly: filters.staleOnly ? true : undefined,
})

/** The filters of the member catalogue. */
export interface StoreCatalogFilters {
  search: string
  categoryId: string
  availabilityId: string
  sortBy: string
  pageIndex: number
}

/** No filter, the newest items first, the first page. */
export const emptyStoreCatalogFilters = (): StoreCatalogFilters => ({ search: '', categoryId: '', availabilityId: '', sortBy: 'newest', pageIndex: 0 })

/** Where the Shop was left: its filters, the typed search and the layout of the items; carried in `location.state` so Back To Store returns to the same view. */
export interface StoreShopState {
  filters: StoreCatalogFilters
  searchText: string
  view: 'grid' | 'list'
}

/** No filter on the Master Stock Update tab, the first page. */
export const emptyStoreStockFilters = (): StoreStockFilters => ({ search: '', categoryId: '', pageIndex: 0 })

/** The query of the Master Stock Update tab: a page of the items that are not archived, by name, filtered by the category and the debounced search. */
export const toStoreStockQuery = (filters: StoreStockFilters, search: string): StoreItemQuery => ({
  pageNumber: filters.pageIndex + 1,
  pageSize: STORE_STOCK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  categoryId: toPositiveInt(filters.categoryId),
})

/** The category chips of the member page: `All Items (24)` and each category with its published items; the chip ids are the category ids as text (`''` for all). */
export const catalogCategoryChips = (categories: StoreCatalogCategory[]): { id: string; label: string }[] => [
  { id: '', label: `All Items (${String(categories.reduce((sum, category) => sum + category.publishedItems, 0))})` },
  ...categories.map((category) => ({ id: idToText(category.id), label: `${category.name} (${String(category.publishedItems)})` })),
]

/** The query of the catalogue: 24 items a page; the price sorts upwards and the rest as the API's default for the key. */
export const toStoreCatalogQuery = (filters: StoreCatalogFilters, search: string): StoreCatalogQuery => ({
  pageNumber: filters.pageIndex + 1,
  pageSize: STORE_CATALOG_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: filters.sortBy,
  categoryId: toPositiveInt(filters.categoryId),
  availabilityId: toPositiveInt(filters.availabilityId),
})

/** The options of a lookup select. */
export const lookupOptions = (items: StoreLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

//#endregion

//#region Display

/** The quantity with its unit (`12 Box`), or the empty text when the store hides it. */
export const quantityText = (quantity: number | null, unitName: string | null): string => (quantity === null ? '' : joinFilled([String(quantity), unitName], ' '))

/** The price with the store currency (`USD 12.50`), or the empty text when there is none; a price note follows (`From`). */
export const priceText = (price: number | null, currency: string | null, note?: string | null): string => (price === null ? '' : joinFilled([note, currency, formatAmount(price)], ' '))

/** The text of a time of the API (`09:00:00`) as it is read (`9:00 AM`). */
export const timeText = (value: string | null): string => {
  const time = toInputTime(value)
  return time === '' ? '' : format(parse(time, 'HH:mm', new Date()), 'h:mm a')
}

/** The opening hours of one weekday as text: `9:00 AM - 1:00 PM` or `Closed`. */
export const hoursText = (hour: StoreHour | undefined): string => (hour?.isOpen ? `${timeText(hour.openTime)} - ${timeText(hour.closeTime)}` : 'Closed')

/**
 * The opening hours of the week as short lines for the pages: the days that share the same hours are one line (`Mon - Sat: 9:00 AM - 6:00 PM`, `Sun: 9:00 AM - 1:00 PM`);
 * a run of closed days reads `Closed`. The seven rows are 1 Monday to 7 Sunday.
 */
export const storeHoursLines = (hours: StoreHour[]): string[] => {
  const days = STORE_WEEKDAYS_SHORT.map((name, index) => {
    const hour = hours.find((row) => row.dayOfWeek === index + 1)
    return { name, text: hoursText(hour) }
  })
  const lines: string[] = []
  let start = 0
  for (let index = 1; index <= days.length; index += 1) {
    if (index === days.length || days[index]?.text !== days[start]?.text) {
      const first = days[start]
      const last = days[index - 1]
      if (first && last) lines.push(`${first.name === last.name ? first.name : `${first.name} - ${last.name}`}: ${first.text}`)
      start = index
    }
  }
  return lines
}

/** Today's opening hours from the seven rows of the API (1 Monday to 7 Sunday), picked on the browser's day. */
export const todaysHoursText = (banner: StoreCatalogBanner): string => {
  const today = banner.hours.find((hour) => hour.dayOfWeek === getISODay(new Date()))
  return today?.isOpen ? `Open Today ${hoursText(today)}` : 'Closed Today'
}

/** The slices of Items by Availability: the published items by availability, then the drafts and the unpublished items; together they are the total of the dashboard. */
export const overviewAvailabilityData = (overview: StoreOverview): StoreChartDatum[] => [
  { name: 'Available', value: overview.availableItems },
  { name: 'Low Stock', value: overview.lowStockItems },
  { name: 'Out Of Stock', value: overview.outOfStockItems },
  { name: 'Draft', value: overview.draftItems },
  { name: 'Unpublished', value: overview.unpublishedItems },
]

/** The longest bar of Items by Category, so every bar shares one scale (never below 1). */
export const overviewCategoryMax = (overview: StoreOverview): number => Math.max(1, ...overview.categories.map((category) => category.items))

//#endregion

//#region Items

/** A new item form. */
export const emptyStoreItem = (): StoreItemFormValues => ({
  categoryId: '', name: '', code: '', shortDescription: '', fullDescription: '', quantity: '', unitId: '', lowStockLevel: '', price: '', priceNote: '', isFeatured: false, newUntil: '', notesForOffice: '', photos: [],
})

/** Fills the edit form from the API row (the new photos start empty). */
export const toStoreItemFormValues = (item: StoreItem): StoreItemFormValues => ({
  categoryId: idToText(item.categoryId),
  name: item.name,
  code: item.code ?? '',
  shortDescription: item.shortDescription ?? '',
  fullDescription: item.fullDescription ?? '',
  quantity: intToText(item.quantity),
  unitId: idToText(item.unitId),
  lowStockLevel: intToText(item.lowStockLevel),
  price: item.price === null ? '' : String(item.price),
  priceNote: item.priceNote ?? '',
  isFeatured: item.isFeatured,
  newUntil: isoDatePart(item.newUntil),
  notesForOffice: item.notesForOffice ?? '',
  photos: [],
})

/** The JSON body of a save: an update carries the id and the row version the form read; the price and its note are always sent (staff set prices whether or not members see them). */
export const toStoreItemInput = (v: StoreItemFormValues, id?: number, rowVersion?: number, publishAfterSave?: boolean): StoreItemInput => ({
  id,
  rowVersion,
  categoryId: toPositiveInt(v.categoryId) ?? 0,
  name: v.name.trim(),
  code: emptyToUndefined(v.code.trim()),
  shortDescription: emptyToUndefined(v.shortDescription.trim()),
  fullDescription: emptyToUndefined(v.fullDescription.trim()),
  quantity: toNumberOrUndefined(v.quantity) ?? 0,
  unitId: toPositiveInt(v.unitId),
  lowStockLevel: toNumberOrUndefined(v.lowStockLevel),
  price: toNumberOrUndefined(v.price),
  priceNote: emptyToUndefined(v.priceNote.trim()),
  isFeatured: v.isFeatured,
  newUntil: emptyToUndefined(v.newUntil),
  notesForOffice: emptyToUndefined(v.notesForOffice.trim()),
  publishAfterSave: id === undefined ? publishAfterSave : undefined,
})

/** A new quantity dialog: set a number, starting from the current one. */
export const quantityFormValues = (row: StoreItemRow): StoreQuantityFormValues => ({ mode: STORE_QUANTITY_MODE.set, quantity: intToText(row.quantity), reason: '' })

/** The body of a quantity change. */
export const toStoreItemQuantityInput = (id: number, v: StoreQuantityFormValues): StoreItemQuantityInput => ({
  id,
  quantity: toNumberOrUndefined(v.quantity) ?? 0,
  isAdjustment: v.mode === STORE_QUANTITY_MODE.adjust,
  reason: emptyToUndefined(v.reason.trim()),
})

/** The quantity grid of the selected items: their current numbers, and an empty reason. */
export const quantityGridValues = (rows: StoreItemRow[]): StoreQuantityGridFormValues => ({
  rows: rows.map((row) => ({ itemId: row.id, name: row.name, quantity: intToText(row.quantity) })),
  reason: '',
})

/** The body of the quantity grid save. */
export const toStoreItemQuantitiesInput = (v: StoreQuantityGridFormValues): StoreItemQuantitiesInput => ({
  rows: v.rows.map((row) => ({ itemId: row.itemId, quantity: toNumberOrUndefined(row.quantity) ?? 0 })),
  reason: emptyToUndefined(v.reason.trim()),
})

/** What an Announce click hands to the add-announcement form (`location.state`): the title and the text of the API. */
export const announcementState = (title: string, text: string): { title: string; content: string } => ({ title, content: text })

//#endregion

//#region Categories

/** A new category dialog. */
export const emptyStoreCategory = (): StoreCategoryFormValues => ({ name: '', description: '', displayOrder: '', isInUse: true })

/** Fills the edit dialog from the API row. */
export const toStoreCategoryFormValues = (category: StoreCategory): StoreCategoryFormValues => ({
  name: category.name,
  description: category.description ?? '',
  displayOrder: intToText(category.displayOrder),
  isInUse: category.isInUse,
})

/** The JSON body of a category save. */
export const toStoreCategoryInput = (v: StoreCategoryFormValues, id?: number): StoreCategoryInput => ({
  id,
  name: v.name.trim(),
  description: emptyToUndefined(v.description.trim()),
  displayOrder: toNumberOrUndefined(v.displayOrder),
  isInUse: v.isInUse,
})

//#endregion

//#region Settings

/** The seven weekdays of the form, in order, from the rows of the API (a missing day is closed). */
export const toStoreHourFormValues = (hours: StoreHour[]): StoreHourFormValues[] =>
  STORE_WEEKDAYS.map((_, index) => {
    const hour = hours.find((item) => item.dayOfWeek === index + 1)
    return { dayOfWeek: index + 1, isOpen: hour?.isOpen ?? false, openTime: toInputTime(hour?.openTime ?? null), closeTime: toInputTime(hour?.closeTime ?? null) }
  })

/** Fills the Store Settings form from the API row. */
export const toStoreSettingFormValues = (setting: StoreSetting): StoreSettingFormValues => ({
  isEnabled: setting.isEnabled,
  storeName: setting.storeName,
  about: setting.about ?? '',
  location: setting.location ?? '',
  mapLink: setting.mapLink ?? '',
  contactPhone: formatUsPhone(setting.contactPhone),
  contactEmail: setting.contactEmail ?? '',
  hoursNote: setting.hoursNote ?? '',
  noticeText: setting.noticeText ?? '',
  noticeFrom: isoDatePart(setting.noticeFrom),
  noticeTo: isoDatePart(setting.noticeTo),
  showPrices: setting.showPrices,
  currency: setting.currency ?? '',
  showQuantity: setting.showQuantity,
  staleAfterDays: intToText(setting.staleAfterDays),
  defaultLowStock: intToText(setting.defaultLowStock),
  hours: toStoreHourFormValues(setting.hours),
})

/** A form before the settings arrive (never shown; the page waits for the API). */
export const emptyStoreSetting = (): StoreSettingFormValues => ({
  isEnabled: false, storeName: '', about: '', location: '', mapLink: '', contactPhone: '', contactEmail: '', hoursNote: '', noticeText: '', noticeFrom: '', noticeTo: '', showPrices: false, currency: '',
  showQuantity: true, staleAfterDays: '30', defaultLowStock: '', hours: toStoreHourFormValues([]),
})

/** The JSON body of the settings save: the times of a closed day are not sent. */
export const toStoreSettingInput = (v: StoreSettingFormValues): StoreSettingInput => ({
  isEnabled: v.isEnabled,
  storeName: v.storeName.trim(),
  about: emptyToUndefined(v.about.trim()),
  location: emptyToUndefined(v.location.trim()),
  mapLink: emptyToUndefined(v.mapLink.trim()),
  contactPhone: emptyToUndefined(v.contactPhone.trim()),
  contactEmail: emptyToUndefined(v.contactEmail.trim()),
  hoursNote: emptyToUndefined(v.hoursNote.trim()),
  noticeText: emptyToUndefined(v.noticeText.trim()),
  noticeFrom: emptyToUndefined(v.noticeFrom),
  noticeTo: emptyToUndefined(v.noticeTo),
  showPrices: v.showPrices,
  currency: emptyToUndefined(v.currency.trim().toUpperCase()),
  showQuantity: v.showQuantity,
  staleAfterDays: toNumberOrUndefined(v.staleAfterDays) ?? 0,
  defaultLowStock: toNumberOrUndefined(v.defaultLowStock),
  hours: v.hours.map((hour) => ({ dayOfWeek: hour.dayOfWeek, isOpen: hour.isOpen, openTime: hour.isOpen ? toApiTime(hour.openTime) : undefined, closeTime: hour.isOpen ? toApiTime(hour.closeTime) : undefined })),
})

//#endregion

//#region Print

/** The lines of the letterhead of a printed list. */
export const storeLetterhead = (header: StoreReportHeader): string[] => [
  header.parishName,
  joinFilled([header.addressLine1, header.addressLine2, header.city, header.stateName, header.zipCode, header.countryName]),
  header.dioceseName,
]

/** The line under a print: the time it was read (local time) and the caller. */
export const storePrintedLine = (print: StoreItemPrint): string =>
  print.header.printedBy ? `Printed On ${formatDateTime(print.printedOn)} By ${print.header.printedBy}` : `Printed On ${formatDateTime(print.printedOn)}`

/** The name of the exported file. */
export const STORE_EXPORT_FILE_NAME = 'virtual-store-items.xlsx'

//#endregion

//#region Units

/** A new unit dialog. */
export const emptyStoreUnit = (): StoreUnitFormValues => ({ name: '', isActive: true })

/** Fills the edit dialog from the API row. */
export const toStoreUnitFormValues = (unit: StoreUnit): StoreUnitFormValues => ({ name: unit.name, isActive: unit.isActive })

/** The JSON body of a unit save. */
export const toStoreUnitInput = (v: StoreUnitFormValues, id?: number): StoreUnitInput => ({ id, name: v.name.trim(), isActive: v.isActive })

//#endregion
