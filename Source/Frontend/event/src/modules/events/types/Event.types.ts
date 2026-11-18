import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The tabs of the event list as the API sends them (`tab`): 0 All, 1 Ongoing, 2 Upcoming, 3 Past. The API derives them from the dates and its own clock. */
export type EventTabValue = 0 | 1 | 2 | 3

/** The key of a tab in the tab strip. */
export type EventTabKey = 'all' | 'ongoing' | 'upcoming' | 'past'

/** One tab of the event list: its key, its label and the value the API takes. */
export interface EventTab {
  key: EventTabKey
  label: string
  value: EventTabValue
}

/** The time of an event in its own time zone: the API converts to and from UTC, so the browser clock and zone decide nothing. Dates are `yyyy-MM-dd`, times `HH:mm`. */
export interface EventSchedule {
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  timeZoneId: string
}

/** A row of the event list (`Event/GetEvents`). */
export interface EventListRow extends EventSchedule {
  id: number
  name: string
  locationName: string
  categoryName: string
  statusName: string
  /** True when the status of the event is the system status "Completed": the event is locked. */
  isCompleted: boolean
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** One row of the event list (`Event/GetEvents`): the list columns plus the summary the legacy event cards showed. */
export interface EventListSummaryRow extends EventListRow {
  /** The id of the cover image (the first image; the file is read through `EventFile/GetEventImage`), or null when the event has no image. */
  coverImageId: number | null
  /** The checklist tasks of the event and how many are completed. */
  checklistTotal: number
  checklistDone: number
  /** The attendees of the bookings that are not cancelled. */
  participantCount: number
}

/** A stored cover image of an event (the file itself is read through `EventFile/GetEventImage`). */
export interface EventImage {
  id: number
  fileName: string
  sortOrder: number
}

/** The event of the form and the view page (`Event/GetEventById`). */
export interface EventDetail extends EventListRow {
  description: string
  /** 0 Offline, 1 Online. */
  modeOfEvent: number
  numberOfParticipants: number
  tags: string | null
  isFundRaising: boolean
  targetAmount: number | null
  currencyCode: string | null
  isVolunteerRequired: boolean
  maxVolunteers: number
  isGlobalShare: boolean
  locationId: number
  categoryId: number
  eventTypeId: number | null
  eventTypeName: string | null
  statusId: number
  coordinatorUserId: number
  coordinatorName: string
  greeting1: string | null
  greeting2: string | null
  organizerLogoFileName: string | null
  images: EventImage[]
}

/** The nine module switches of one event, as on Event Settings (`EventSetting/GetEventSetting`; the API sends more). */
export interface EventModuleSwitches {
  checklistEnabled: boolean
  budgetEnabled: boolean
  donationEnabled: boolean
  inKindGiftsEnabled: boolean
  registrationFormEnabled: boolean
  discountsEnabled: boolean
  sponsorsEnabled: boolean
  speakersEnabled: boolean
  photoGalleryEnabled: boolean
}

/** One page of the edit page's tabs: its menu path and when the event shows it. */
export interface EventModuleRule {
  path: string
  shown: (event: EventDetail, switches: EventModuleSwitches) => boolean
}

/** The query of the event list: the tab and the server paging (`sortBy`: `name`, `startsAt`, `endsAt`, `location`, `status`). */
export interface EventQuery extends PageQuery {
  tab: EventTabValue
}

/** The body of an add and of an update (`Event/SaveEvent`, `Event/UpdateEvent`). The parish and the user are never sent: the API takes them from the token. */
export interface EventInput extends EventSchedule {
  name: string
  description: string
  modeOfEvent: number
  numberOfParticipants: number
  tags: string | null
  isFundRaising: boolean
  targetAmount: number | null
  isVolunteerRequired: boolean
  maxVolunteers: number
  isGlobalShare: boolean
  locationId: number
  categoryId: number
  eventTypeId: number | null
  statusId: number
  coordinatorUserId: number
}

/** The body of the status change (`Event/UpdateEventStatus`). */
export interface EventStatusInput {
  statusId: number
}

/** The body of the greetings card (`Event/UpdateGreetings`). */
export interface EventGreetingsInput {
  greeting1: string
  greeting2: string
}

/** One row of a lookup list of the form (location, category, event type, status). */
export interface EventLookup {
  id: number
  name: string
}

/** The lists of the form (`Event/GetEventOptions`): the lookups of the parish (at most 500 each) and the time zone names. */
export interface EventOptions {
  locations: EventLookup[]
  categories: EventLookup[]
  eventTypes: EventLookup[]
  statuses: EventLookup[]
  timeZones: string[]
}

/** A user of the parish who may coordinate an event (`Event/GetCoordinators`). */
export interface Coordinator {
  id: number
  name: string
  email: string
}

/** The query of the coordinator search: the server paging and the typed text. */
export type CoordinatorQuery = PageQuery

/** The two greeting texts of the event form (saved by their own endpoint together with the event). */
export interface EventGreetingsFormValues {
  greeting1: string
  greeting2: string
}

/** The values of the event form. Selects hold the id as text; the numbers are `undefined` while the field is empty. */
export interface EventFormValues extends EventSchedule, EventGreetingsFormValues {
  name: string
  description: string
  /** `'0'` Offline or `'1'` Online. */
  modeOfEvent: string
  numberOfParticipants?: number | undefined
  tags: string
  isFundRaising: boolean
  targetAmount?: number | undefined
  isVolunteerRequired: boolean
  maxVolunteers?: number | undefined
  isGlobalShare: boolean
  locationId: string
  categoryId: string
  eventTypeId: string | null
  statusId: string
  coordinatorUserId: string
}
