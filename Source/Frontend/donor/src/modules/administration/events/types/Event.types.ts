import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A row of the event list (`Event/GetList`): a not-deleted event of the token's organisation; `statusId` is the shown status. */
export interface EventSummary {
  eventId: number
  eventName: string
  startDate: string | null
  endDate: string | null
  location: string
  isFundRaising: boolean
  targetAmount: number
  statusId: number
  itemCount: number
  imageCount: number
  /** Overall Funds Raised: the counted donations of the event (paid online, cash, gift estimates, approved cheques). */
  raisedAmount: number
  /** Donor Count: the distinct donors of the counted donations. */
  donorCount: number
  /** In Kind Gifts: the event has an active item. */
  hasInKindItems: boolean
  /** Posted On: when the event was created. */
  postedOn: string | null
}

/** The query of the event list: the paged query plus the shown status (1 to 4) and the start-date range (`yyyy-MM-dd`). */
export interface EventListQuery extends PageQuery {
  statusId?: number
  dateFrom?: string
  dateTo?: string
}

/** An item of an event (`Event/GetById`); dates `yyyy-MM-dd` or null. */
export interface EventItem {
  itemId: number
  itemName: string
  requiredQuantity: number
  purpose: string | null
  dateFrom: string | null
  dateTo: string | null
  isActive: boolean
}

/** An image of an event (`Event/GetById`), shown through `Event/GetImage`. */
export interface EventImage {
  eventImageId: number
  sortOrder: number
}

/** One event with its items and images (`Event/GetById`); times are `HH:mm:ss`, `statusId` the stored status, `displayStatusId` the shown one. */
export interface EventDetail {
  eventId: number
  eventName: string
  description: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  location: string
  isFundRaising: boolean
  targetAmount: number
  statusId: number
  displayStatusId: number
  isGlobalShare: boolean
  createdOn: string | null
  items: EventItem[]
  images: EventImage[]
}

/** An item row of the body of `Event/Create` and `Event/Update`: `itemId` null for a new row. */
export interface EventItemInput {
  itemId: number | null
  itemName: string
  requiredQuantity: number
  purpose: string
  dateFrom: string | null
  dateTo: string | null
  isActive: boolean
}

/** The body of `Event/Create` (the organisation and the creator come from the token); dates `yyyy-MM-dd`, times `HH:mm:ss`. */
export interface EventInput {
  eventName: string
  description: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  location: string
  isFundRaising: boolean
  targetAmount: number
  statusId: number
  isGlobalShare: boolean
  items: EventItemInput[]
}

/** The body of `Event/Update`: `items` is the whole list (a missing item is removed). */
export interface EventUpdateInput extends EventInput {
  eventId: number
}

/** The answer of `Event/Create`. */
export interface EventCreated {
  outcome: number
  eventId: number
}

/** The answer of `Event/UploadImage`. */
export interface EventImageCreated {
  outcome: number
  eventId: number
  eventImageId: number
}

/** An entry of `Event/GetPicker`: the organisation's fund-raising events. */
/** `Event/GetDateRange`: the earliest and latest start date of the organisation's events (the default of the Start Date From / To filter), null when it has none. */
export interface EventDateRange {
  dateFrom: string | null
  dateTo: string | null
}

export interface EventPickerItem {
  eventId: number
  eventName: string
  startDate: string | null
  endDate: string | null
  statusId: number
  isDeleted: boolean
}

/** What the edit route receives in `location.state` (rule F-22). */
export interface EventRouteState {
  id: number
}

/** An item row of the form: `rowKey` is the stable key of the row (`Item12` for a saved item, `New1` for an added one), used for the row and control ids. */
export interface EventItemFormValues {
  rowKey: string
  itemId: number | null
  itemName: string
  requiredQuantity: number | undefined
  purpose: string
  dateFrom: string
  dateTo: string
  isActive: boolean
}

/** The values of the event form: dates `yyyy-MM-dd`, times `HH:mm`, the status as the select text, the amount as a number. */
export interface EventFormValues {
  eventName: string
  description: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  location: string
  statusId: string
  isFundRaising: boolean
  targetAmount: number | undefined
  isGlobalShare: boolean
  items: EventItemFormValues[]
}
