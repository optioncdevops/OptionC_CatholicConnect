import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a role, a parish). */
export interface EventLookup {
  id: number
  name: string
}

/** A category offered to the diocese (`IsSystem`: a system category offered in every diocese). */
export interface EventCategory extends EventLookup {
  isSystem: boolean
}

/** One row of the grid (`ChurchEventListResult`); dates are `yyyy-MM-dd`, times `HH:mm` or null, `publishAt` a UTC instant. */
export interface EventRow {
  id: number
  title: string
  categoryName: string
  startDate: string
  endDate: string
  isAllDay: boolean
  timeFrom: string | null
  timeTo: string | null
  recurrence: number
  venueName: string | null
  status: number
  publishAt: string
  isFeatured: boolean
  isDiocese: boolean
  isEditable: boolean
  hasBanner: boolean
}

/** The event itself (the first result set of `GetEventById`). */
export interface EventItem {
  id: number
  parishId: number | null
  categoryId: number
  categoryName: string
  title: string
  startDate: string
  endDate: string
  isAllDay: boolean
  timeFrom: string | null
  timeTo: string | null
  scheduleNote: string | null
  venueName: string | null
  address: string | null
  mapUrl: string | null
  onlineMeetingUrl: string | null
  recurrence: number
  recurrenceUntil: string | null
  shortDescription: string
  description: string
  isRegistrationRequired: boolean
  registrationUrl: string | null
  registrationDeadline: string | null
  costInfo: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  bannerOriginalName: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  isEditable: boolean
  isDiocese: boolean
  hasBanner: boolean
}

/** A gallery image (kind 1) or the flyer (kind 2) of an event. */
export interface EventFile {
  id: number
  kind: number
  originalName: string
  contentType: string
  sizeBytes: number
  sortOrder: number
}

/** Another upcoming event of the same category (the sixth result set of `GetEventById`). */
export interface EventRelated {
  id: number
  title: string
  startDate: string
  endDate: string
}

/** One event with its audience, files and related events (`ChurchEventDetailResult`). */
export interface EventDetail {
  item: EventItem
  parishes: EventLookup[]
  roles: EventLookup[]
  files: EventFile[]
  related: EventRelated[]
}

/** The lists of the form and the filters (`ChurchEventOptionsResult`): the categories, the roles offered as the audience and the live main parishes of the diocese. */
export interface EventOptions {
  categories: EventCategory[]
  roles: EventLookup[]
  parishes: EventLookup[]
}

/** One occurrence of a published event inside the asked range (`CalendarOccurrenceResult`); dates `yyyy-MM-dd`, times `HH:mm` or null. */
export interface EventOccurrence {
  eventId: number
  title: string
  categoryId: number
  categoryName: string
  occurrenceStart: string
  occurrenceEnd: string
  isAllDay: boolean
  timeFrom: string | null
  timeTo: string | null
  isDiocese: boolean
}

/** Where an event of the Month view comes from: the diocese's own events or a parish's (`isDiocese`). */
export type EventCalendarSource = 'diocese' | 'parish'

/**
 * What the Month view hands to `/view-event` in `location.state` (with the event `id`) and gets back from its Back button: the screen it was opened from and
 * the month, category and sources it showed, so the calendar opens where the person left it.
 */
export interface EventCalendarReturnState {
  /** The first day of the shown month, `yyyy-MM-dd`. */
  month: string
  categoryId: string
  sources: EventCalendarSource[]
}

/** The query of `GetEventCalendar`: the days of the shown grid (`yyyy-MM-dd`, at most 62 days) and an optional category. */
export interface EventCalendarQuery {
  fromDate: string
  toDate: string
  categoryId?: number
}

/** The query of the grid (`ChurchEventQueryDTO`; the Diocese portal sends no `source`): `when` 0 all, 1 upcoming, 2 past. */
export interface EventQuery extends PageQuery {
  categoryId?: number
  status?: number
  isFeatured?: boolean
  when?: number
}

/** The filters of the grid as the selects keep them (an id text, `''` for every value). */
export interface EventFilters {
  categoryId: string
  status: string
  when: string
}

/** The values of the form; `publishAt` and `expiresAt` are the local `yyyy-MM-ddTHH:mm` of the date-time fields. */
export interface EventFormValues {
  categoryId: string
  title: string
  startDate: string
  endDate: string
  isAllDay: boolean
  timeFrom: string
  timeTo: string
  scheduleNote: string
  venueName: string
  address: string
  mapUrl: string
  onlineMeetingUrl: string
  recurrence: string
  recurrenceUntil: string
  shortDescription: string
  description: string
  isRegistrationRequired: boolean
  registrationUrl: string
  registrationDeadline: string
  costInfo: string
  contactName: string
  contactEmail: string
  contactPhone: string
  status: string
  /** The id of a saved event, shown read only on an edit; empty on an add. */
  eventId: string
  /** Optional for a draft. */
  publishAt: string
  expiresAt: string
  isFeatured: boolean
  allParishes: boolean
  parishIds: string[]
  roleIds: string[]
}

/** The JSON body of `SaveEvent` (`ChurchEventDTO`). */
export interface EventInput {
  categoryId: number
  title: string
  startDate: string
  endDate: string
  isAllDay: boolean
  timeFrom: string | null
  timeTo: string | null
  scheduleNote: string | null
  venueName: string | null
  address: string | null
  mapUrl: string | null
  onlineMeetingUrl: string | null
  recurrence: number
  recurrenceUntil: string | null
  shortDescription: string
  description: string
  isRegistrationRequired: boolean
  registrationUrl: string | null
  registrationDeadline: string | null
  costInfo: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  parishIds: number[]
  roleIds: number[]
}

/** The JSON body of `UpdateEvent` (`ChurchEventUpdateDTO`). */
export interface EventUpdateInput extends EventInput {
  id: number
}

/** The news categories a converted event may get (the categories of `News/GetNewsOptions`; the roles and parishes of that answer are not read). */
export interface EventNewsOptions {
  categories: EventLookup[]
}

/** The JSON body of `SupportData/SaveSupportData` (Data Acquisition): a new row of one support list of the diocese, by name (the quick add of a category). */
export interface EventSupportDataInput {
  supportDataId: number
  name: string
}

/** The JSON body of `News/ConvertEventToNews` (`NewsConvertEventDTO`): the finished, published event and the news category of the new draft item. */
export interface EventConvertToNewsInput {
  eventId: number
  categoryId: number
}

/** The form of the Convert To News dialog. */
export interface EventConvertToNewsFormValues {
  categoryId: string
}
