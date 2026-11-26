import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a unit, a publish status, an availability, a category). */
export interface StoreLookup {
  id: number
  name: string
}

//#region Settings

/** The opening hours of one weekday (`StoreHourResult`): 1 Monday to 7 Sunday; the times are `HH:mm:ss` or null. */
export interface StoreHour {
  dayOfWeek: number
  isOpen: boolean
  openTime: string | null
  closeTime: string | null
}

/** The columns the store settings and the member banner share (`StoreSettingBaseResult`). */
export interface StoreSettingBase {
  isEnabled: boolean
  storeName: string
  about: string | null
  location: string | null
  mapLink: string | null
  contactPhone: string | null
  contactEmail: string | null
  hoursNote: string | null
  noticeText: string | null
  showPrices: boolean
  currency: string | null
  showQuantity: boolean
  hours: StoreHour[]
}

/** The member banner (`StoreCatalogBannerResult`); also answered while the store is off (`isEnabled` false). */
export type StoreCatalogBanner = StoreSettingBase

/** The settings of the parish (`StoreSettingResult`). */
export interface StoreSetting extends StoreSettingBase {
  parishId: number
  noticeFrom: string | null
  noticeTo: string | null
  staleAfterDays: number
}

/** The values of the Store Settings form; every number and time is text. */
export interface StoreSettingFormValues {
  isEnabled: boolean
  storeName: string
  about: string
  location: string
  mapLink: string
  contactPhone: string
  contactEmail: string
  hoursNote: string
  noticeText: string
  noticeFrom: string
  noticeTo: string
  showPrices: boolean
  currency: string
  showQuantity: boolean
  staleAfterDays: string
  hours: StoreHourFormValues[]
}

/** The hours of one weekday in the form: the times are `HH:mm`. */
export interface StoreHourFormValues {
  dayOfWeek: number
  isOpen: boolean
  openTime: string
  closeTime: string
}

/** The JSON body of `SaveStoreSetting` (`StoreSettingDTO`). */
export interface StoreSettingInput {
  isEnabled: boolean
  storeName: string
  about?: string
  location?: string
  mapLink?: string
  contactPhone?: string
  contactEmail?: string
  hoursNote?: string
  noticeText?: string
  noticeFrom?: string
  noticeTo?: string
  showPrices: boolean
  currency?: string
  showQuantity: boolean
  staleAfterDays: number
  hours: StoreHourInput[]
}

/** One weekday of the body of `SaveStoreSetting` (`StoreHourDTO`). */
export interface StoreHourInput {
  dayOfWeek: number
  isOpen: boolean
  openTime?: string
  closeTime?: string
}

//#endregion

//#region Categories

/** One category (`StoreCategoryResult`), with the published and the total item counts. */
export interface StoreCategory {
  id: number
  name: string
  description: string | null
  displayOrder: number | null
  isInUse: boolean
  publishedItems: number
  totalItems: number
}

/** The query of the Categories grid. */
export type StoreCategoryQuery = PageQuery

/** The values of the category dialog. */
export interface StoreCategoryFormValues {
  name: string
  description: string
  displayOrder: string
  isInUse: boolean
}

/** The JSON body of `SaveStoreCategory` / `UpdateStoreCategory`. */
export interface StoreCategoryInput {
  id?: number
  name: string
  description?: string
  displayOrder?: number
  isInUse: boolean
}

//#endregion

//#region Items (staff)

/** The columns every item row shares (`StoreItemBaseResult`). */
export interface StoreItemBase {
  id: number
  name: string
  categoryName: string
  unitName: string | null
  availabilityId: number
  isFeatured: boolean
  mainImageId: number | null
  lastUpdated: string
  isStale: boolean
}

/** One row of the Items grid (`StoreItemListResult`). */
export interface StoreItemRow extends StoreItemBase {
  code: string | null
  quantity: number
  publishStatus: number
  price: number | null
}

/** One photo of an item (`StoreItemImageResult`). */
export interface StoreItemImage {
  id: number
  originalFileName: string
  sizeBytes: number
  isMain: boolean
}

/** One item with the office notes, the photos and the row version (`StoreItemResult`). */
export interface StoreItem extends StoreItemBase {
  categoryId: number
  code: string | null
  shortDescription: string | null
  fullDescription: string | null
  quantity: number
  unitId: number | null
  lowStockLevel: number | null
  price: number | null
  priceNote: string | null
  newUntil: string | null
  notesForOffice: string | null
  publishStatus: number
  rowVersion: number
  createdAt: string
  updatedAt: string | null
  storeName: string
  images: StoreItemImage[]
}

/** The lists of the item form and the grid filters (`StoreItemOptionsResult`). */
export interface StoreItemOptions {
  categories: StoreLookup[]
  units: StoreLookup[]
  publishStatuses: StoreLookup[]
  availabilities: StoreLookup[]
}

/** The query of the Items grid and of its print and export. */
export interface StoreItemQuery extends PageQuery {
  categoryId?: number
  availabilityId?: number
  publishStatus?: number
  featuredOnly?: boolean
  staleOnly?: boolean
}

/** One change of an item (`StoreItemHistoryResult`). */
export interface StoreItemHistory {
  field: string
  oldValue: string | null
  newValue: string | null
  reason: string | null
  changedByName: string | null
  changedAt: string
}

/** The text the Announce button hands to the announcement form (`StoreItemAnnouncementResult`). */
export interface StoreItemAnnouncement {
  itemId: number
  title: string
  text: string
  mainImageId: number | null
}

/** The values of the item form; every number is text. */
export interface StoreItemFormValues {
  categoryId: string
  name: string
  code: string
  shortDescription: string
  fullDescription: string
  quantity: string
  unitId: string
  lowStockLevel: string
  price: string
  priceNote: string
  isFeatured: boolean
  newUntil: string
  notesForOffice: string
  photos: File[]
}

/** The JSON body of `SaveStoreItem` (`StoreItemDTO`); an update adds `id` and `rowVersion` (`StoreItemUpdateDTO`). */
export interface StoreItemInput {
  id?: number
  rowVersion?: number
  categoryId: number
  name: string
  code?: string
  shortDescription?: string
  fullDescription?: string
  quantity: number
  unitId?: number
  lowStockLevel?: number
  price?: number
  priceNote?: string
  isFeatured: boolean
  newUntil?: string
  notesForOffice?: string
  publishAfterSave?: boolean
}

/** The body of `UpdateStoreItemStatus` (`StoreItemStatusDTO`): 1 Publish, 2 Unpublish, 3 Archive, 4 Restore, 5 Feature, 6 Unfeature. */
export interface StoreItemStatusInput {
  ids: number[]
  operation: number
}

/** The body of `UpdateStoreItemQuantity` (`StoreItemQuantityDTO`): a new number, or an adjustment (add or subtract), with a reason. */
export interface StoreItemQuantityInput {
  id: number
  quantity: number
  isAdjustment: boolean
  reason?: string
}

/** The body of `UpdateStoreItemQuantities` (`StoreItemQuantitiesDTO`): the quantity grid. */
export interface StoreItemQuantitiesInput {
  rows: { itemId: number; quantity: number }[]
  reason?: string
}

/** The values of the quantity dialog. */
export interface StoreQuantityFormValues {
  mode: string
  quantity: string
  reason: string
}

/** The values of the quantity grid dialog: one number per selected item, and a reason. */
export interface StoreQuantityGridFormValues {
  rows: { itemId: number; name: string; quantity: string }[]
  reason: string
}

/** The body of `UpdateStoreItemMainImage` (`StoreItemMainImageDTO`). */
export interface StoreItemMainImageInput {
  itemId: number
  imageId: number
}

/** The letterhead of a printed list (`ReportHeaderResult`). */
export interface StoreReportHeader {
  parishName: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateName?: string | null
  zipCode: string
  countryName?: string | null
  dioceseName: string
  pastorName?: string | null
  logo?: string | null
  logoContentType?: string | null
  printedBy?: string | null
}

/** The items ready to print (`ReportPrintResult<StoreItemListResult>`). */
export interface StoreItemPrint {
  header: StoreReportHeader
  title: string
  filterLines: string[]
  rows: StoreItemRow[]
  totalCount: number
  printedOn: string
}

/** What the print page receives in `location.state`: the query of the list and the page to go back to. */
export interface StoreItemPrintState {
  query: StoreItemQuery
  backTo: string
}

//#endregion

//#region Catalogue (members)

/** One card of the catalogue (`StoreCatalogItemResult`): the quantity and the price are null when the store hides them. */
export interface StoreCatalogItem extends StoreItemBase {
  code: string | null
  shortDescription: string | null
  quantity: number | null
  price: number | null
  priceNote: string | null
  isNew: boolean
}

/** One photo of an item in the catalogue (`StoreCatalogImageResult`). */
export interface StoreCatalogImage {
  id: number
  isMain: boolean
}

/** One item with its photos (`StoreCatalogItemDetailResult`). */
export interface StoreCatalogItemDetail extends StoreCatalogItem {
  fullDescription: string | null
  images: StoreCatalogImage[]
}

/** The featured items and the new arrivals (`StoreCatalogHighlightsResult`). */
export interface StoreCatalogHighlights {
  featured: StoreCatalogItem[]
  newArrivals: StoreCatalogItem[]
}

/** A category with published items (`StoreCatalogCategoryResult`). */
export interface StoreCatalogCategory {
  id: number
  name: string
  publishedItems: number
}

/** The query of the catalogue. */
export interface StoreCatalogQuery extends PageQuery {
  categoryId?: number
  availabilityId?: number
}

//#endregion

//#region Dashboard (staff)

/** The counts of the dashboard (`StoreOverviewCountsResult`): the live items by publish status and the published items by availability; the archived items are not in the total. */
export interface StoreOverviewCounts {
  totalItems: number
  publishedItems: number
  draftItems: number
  unpublishedItems: number
  archivedItems: number
  availableItems: number
  lowStockItems: number
  outOfStockItems: number
}

/** One bar of Items by Category (`StoreOverviewCategoryResult`). */
export interface StoreOverviewCategory {
  id: number
  name: string
  items: number
}

/** One row of Recently Updated Items (`StoreOverviewItemResult`). */
export interface StoreOverviewItem {
  id: number
  name: string
  categoryName: string
  price: number | null
  availabilityId: number
  publishStatus: number
  mainImageId: number | null
  lastUpdated: string
}

/** The Virtual Store dashboard (`StoreOverviewResult`). */
export interface StoreOverview extends StoreOverviewCounts {
  showPrices: boolean
  currency: string | null
  categories: StoreOverviewCategory[]
  recentItems: StoreOverviewItem[]
}

/** The shape the donut chart reads: a name and a value. */
export interface StoreChartDatum {
  name: string
  value: number
}

//#endregion

//#region Master stock update (staff)

/** The filters of the Master Stock Update tab. */
export interface StoreStockFilters {
  search: string
  categoryId: string
  pageIndex: number
}

//#endregion
