import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { CurrencyRow } from '@modules/event-context'

/** The tabs of the event list as the API sends them (`tab`): 0 All, 1 Ongoing, 2 Upcoming, 3 Past, 4 Archived. The API derives the first four from the dates and its own clock; they never list an archived event. */
export type EventTabValue = 0 | 1 | 2 | 3 | 4

/** The key of a tab in the tab strip. */
export type EventTabKey = 'all' | 'ongoing' | 'upcoming' | 'past' | 'archived'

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
  /** An archived event is hidden from the lists and read only until it is restored. */
  isArchived: boolean
  description: string
  /** 0 Offline, 1 Online. */
  modeOfEvent: number
  numberOfParticipants: number
  /** The http or https meeting link of an online event, or null. */
  meetingLink: string | null
  isFundRaising: boolean
  targetAmount: number | null
  currencyCode: string | null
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
  /** The currency of the event (ISO 4217); the API keeps the current one when it is empty. */
  currencyCode: string
  isFundRaising: boolean
  targetAmount: number | null
  isGlobalShare: boolean
  /** The location; null for an online event (the API then uses the Online location of the organization). */
  locationId: number | null
  /** The meeting link of an online event; null otherwise. */
  meetingLink: string | null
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

/** A status of the parish (`Event/GetEventOptions`): `systemKey` is 1 Completed, 2 Planned, 3 Ongoing, 4 Cancelled, `null` for a status the parish added. Planned and Ongoing follow the dates of the event. */
export interface EventStatusOption extends EventLookup {
  isCompleted: boolean
  systemKey: number | null
}

/** The lists of the form (`Event/GetEventOptions`): the lookups of the parish (at most 500 each) and the time zone names. */
export interface EventOptions {
  locations: EventLookup[]
  categories: EventLookup[]
  eventTypes: EventLookup[]
  statuses: EventStatusOption[]
  timeZones: string[]
  /** The active currencies an event can use. */
  currencies: CurrencyRow[]
  /** The currency a new event of the organization starts with. */
  defaultCurrencyCode: string
}

/** A user of the parish who may coordinate an event (`Event/GetCoordinators`). */
export interface Coordinator {
  id: number
  name: string
  email: string
}

/** The query of the coordinator search: the server paging and the typed text. */
export type CoordinatorQuery = PageQuery

/** One contact of the Contact Directory (`Contact/GetContacts`) as the picker of "Who To Contact" shows it. */
export interface ContactPick {
  id: number
  firstName: string
  lastName: string | null
  jobTitle: string
  company: string
  email: string
  phone: string
}

/** The query of the contact picker: the server paging and the typed text. */
export type ContactPickQuery = PageQuery

/** The body of `Contact/SaveEventContacts`: the contacts of the directory the participants can contact about the event (the whole list, it replaces the old one). */
export interface EventContactsInput {
  eventId: number
  contactIds: number[]
}

/** The nine module switches of an event (`EventSetting/UpdateEventSetting`); Event Basic Info is always on and is not one of them. */
export interface EventModuleFlags {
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

/** The two greeting texts of the event form (saved by their own endpoint together with the event). */
export interface EventGreetingsFormValues {
  greeting1: string
  greeting2: string
}

/** The values of the event form. Selects hold the id as text; the numbers are `undefined` while the field is empty. */
export interface EventFormValues extends EventSchedule, EventGreetingsFormValues, EventModuleFlags {
  name: string
  description: string
  /** `'0'` Offline or `'1'` Online. */
  modeOfEvent: string
  numberOfParticipants?: number | undefined
  currencyCode: string
  isFundRaising: boolean
  targetAmount?: number | undefined
  isGlobalShare: boolean
  locationId: string
  /** The meeting link text (online events); empty otherwise. */
  meetingLink: string
  categoryId: string
  eventTypeId: string | null
  statusId: string
  coordinatorUserId: string
  /** The ids (as text) of the contacts of the directory chosen as the people to contact about the event. */
  contactIds: string[]
}
