import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ContactPick,
  ContactPickQuery,
  Coordinator,
  CoordinatorQuery,
  EventContactsInput,
  EventDetail,
  EventModuleFlags,
  EventFormValues,
  EventGreetingsFormValues,
  EventGreetingsInput,
  EventInput,
  EventListRow,
  EventListSummaryRow,
  EventLookup,
  EventQuery,
  EventStatusOption,
  EventTab,
  EventTabKey,
  EventTabValue,
  EventSchedule,
} from '../types/Event.types'

/** The five tabs of the event list, in the order shown (the last one lists the archived events). */
export const EVENT_TABS: readonly EventTab[] = [
  { key: 'all', label: 'All', value: 0 },
  { key: 'ongoing', label: 'Ongoing', value: 1 },
  { key: 'upcoming', label: 'Planned', value: 2 },
  { key: 'past', label: 'Completed', value: 3 },
  { key: 'archived', label: 'Archived', value: 4 },
]

/** The tab the list opens on: All (owner instruction 2026-11-24; the legacy list opened on the ongoing events). */
export const DEFAULT_EVENT_TAB: EventTabKey = 'all'

/** The name of Coordinated Universal Time in the time zone list. */
const UTC_TIME_ZONE = 'UTC'

/** The largest page the API serves (backend rule 0.28): the coordinator search asks for pages of at most this size. */
export const COORDINATOR_PAGE_SIZE = 25

/** The page size of the contact picker of the event form. */
export const CONTACT_PICK_PAGE_SIZE = 25

/** The mode of event as the form holds it: the text of the API's 0 (Offline) and 1 (Online). */
export const EVENT_MODES = Object.freeze({ offline: '0', online: '1' } as const)

/** The tab named in the address (`/events?tab=upcoming`, as the Dashboard cards link to it), or the default tab when there is none or the name is unknown. */
export const eventTabFromQuery = (value: string | null): EventTabKey => EVENT_TABS.find((tab) => tab.key === value)?.key ?? DEFAULT_EVENT_TAB

/** The value the API takes for a tab key. */
export const tabValueOf = (key: EventTabKey): EventTabValue => EVENT_TABS.find((tab) => tab.key === key)?.value ?? 0

/** The page query of the table state: the page, the sort and the search. */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event list from the chosen tab and the table state. */
export const toEventQuery = (tab: EventTabKey, state: TableState): EventQuery => ({ tab: tabValueOf(tab), ...toPageQuery(state) })

/** The query of the coordinator search: the typed text, the first page. */
export const toCoordinatorQuery = (search: string): CoordinatorQuery => ({ pageNumber: 1, pageSize: COORDINATOR_PAGE_SIZE, search: emptyToUndefined(search) })

/** The query of the contact picker: the typed text, the first page. */
export const toContactPickQuery = (search: string): ContactPickQuery => ({ pageNumber: 1, pageSize: CONTACT_PICK_PAGE_SIZE, search: emptyToUndefined(search) })

/** The full name of a contact of the picker. */
export const contactPickName = (contact: Pick<ContactPick, 'firstName' | 'lastName'>): string => joinFilled([contact.firstName, contact.lastName], ' ')

/** The label of a contact in the picker: the name, then the company and job title when there are any. */
export const contactPickLabel = (contact: ContactPick): string => {
  const detail = joinFilled([contact.company, contact.jobTitle], ', ')
  return detail === '' ? contactPickName(contact) : `${contactPickName(contact)} (${detail})`
}

/** The picked contacts as the options of the multi select (the id as text); a chosen contact the search no longer returns stays as an option. */
export const toContactPickOptions = (known: ReadonlyMap<number, ContactPick>): Option[] => [...known.values()].map((contact) => ({ value: idToText(contact.id), label: contactPickLabel(contact) }))

/** The ids (as text) of the contacts chosen for an event. */
export const toContactIds = (contacts: readonly ContactPick[]): string[] => contacts.map((contact) => idToText(contact.id))

/** The switches of the form as the body of the module save. */
export const toModuleFlags = (values: EventModuleFlags): EventModuleFlags => ({
  checklistEnabled: values.checklistEnabled,
  budgetEnabled: values.budgetEnabled,
  donationEnabled: values.donationEnabled,
  inKindGiftsEnabled: values.inKindGiftsEnabled,
  registrationFormEnabled: values.registrationFormEnabled,
  discountsEnabled: values.discountsEnabled,
  sponsorsEnabled: values.sponsorsEnabled,
  speakersEnabled: values.speakersEnabled,
  photoGalleryEnabled: values.photoGalleryEnabled,
})

/** The switches of the Event Settings section in the order shown, with the id of each control. */
export const EVENT_MODULE_SWITCHES: readonly { name: keyof EventModuleFlags; label: string; id: string }[] = [
  { name: 'checklistEnabled', label: 'Checklist', id: 'chkChecklist' },
  { name: 'budgetEnabled', label: 'Budget', id: 'chkBudget' },
  { name: 'donationEnabled', label: 'Donation', id: 'chkDonation' },
  { name: 'inKindGiftsEnabled', label: 'In-Kind Gifts', id: 'chkInKindGifts' },
  { name: 'registrationFormEnabled', label: 'Registration Form', id: 'chkRegistrationForm' },
  { name: 'discountsEnabled', label: 'Discounts', id: 'chkDiscounts' },
  { name: 'sponsorsEnabled', label: 'Sponsors', id: 'chkSponsors' },
  { name: 'speakersEnabled', label: 'Speakers', id: 'chkSpeakers' },
  { name: 'photoGalleryEnabled', label: 'Photo Gallery', id: 'chkPhotoGallery' },
]

/**
 * The switches of the Event Settings section grouped by the tab of the event they open, in the order of the tab bar, so a person can see where a switch lives (Discounts is a section of
 * Registration Setup, Speakers and Sponsors share one tab): the group title is the tab title (`MERGED_TABS` of `event-context`), `names` the switches of the tab. The Registration Form switch
 * also governs Tickets (Registration Setup) and Orders (Registrations).
 */
export const EVENT_MODULE_SWITCH_GROUPS: readonly { id: string; title: string; names: readonly (keyof EventModuleFlags)[] }[] = [
  { id: 'cardSettingsChecklist', title: 'Checklist', names: ['checklistEnabled'] },
  { id: 'cardSettingsSpeakersSponsors', title: 'Speakers & Sponsors', names: ['speakersEnabled', 'sponsorsEnabled'] },
  { id: 'cardSettingsPhotos', title: 'Photos & Live Streaming', names: ['photoGalleryEnabled'] },
  { id: 'cardSettingsRegistrationSetup', title: 'Registration Setup', names: ['registrationFormEnabled', 'discountsEnabled'] },
  { id: 'cardSettingsMoney', title: 'Money', names: ['budgetEnabled', 'donationEnabled', 'inKindGiftsEnabled'] },
]

/** The body of the save of the contacts of an event. */
export const toEventContactsInput = (eventId: number, values: EventFormValues): EventContactsInput => ({ eventId, contactIds: values.contactIds.map((id) => toPositiveInt(id) ?? 0).filter((id) => id > 0) })

/** The start or end of an event as one local date-time text (`2026-11-20T09:30`), for the shared date formatter; the zone is never applied. */
export const toLocalDateTime = (date: string, time: string): string => `${date}T${time}`

/** The checklist progress of a list row as the legacy cards showed it: `3 / 8` (done of all tasks), `-` when the event has no task. */
export const checklistText = (row: Pick<EventListSummaryRow, 'checklistDone' | 'checklistTotal'>): string =>
  (row.checklistTotal > 0 ? `${String(row.checklistDone)} / ${String(row.checklistTotal)}` : '-')

/** The label of the mode of event the API stores (0 Offline, 1 Online). */
export const modeLabelOf = (mode: number): string => (String(mode) === EVENT_MODES.online ? 'Online' : 'Offline')

/** Yes or No for a flag of the view page. */
export const toYesNo = (flag: boolean): string => (flag ? 'Yes' : 'No')

/** The target amount of a fund raising event with its currency (USD 1500.5), or an empty text when the event has no target. */
export const targetAmountText = (event: EventDetail): string => (event.targetAmount === null ? '' : String(event.targetAmount))

/** The id of the event in the address (`/events/12/edit`), or `undefined` when it is not a positive whole number. */
export const eventIdFromParam = (param: string | undefined): number | undefined => toPositiveInt(param)

/** A lookup list as the options of a select (the id as text). */
export const toLookupOptions = (items: readonly EventLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The time zone names as the options of a select. */
export const toTimeZoneOptions = (names: readonly string[] | undefined): Option[] => (names ?? []).map((name) => ({ value: name, label: name }))

/**
 * The coordinators of the search as options of a select, with the stored coordinator of the event first when the search does not hold it, so
 * the select can always show the name of the chosen user.
 */
export const toCoordinatorOptions = (items: readonly Coordinator[] | undefined, stored?: { id: number; name: string }): Option[] => {
  const options = (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name, description: item.email }))
  const missing = stored !== undefined && !options.some((option) => option.value === idToText(stored.id))
  return missing ? [{ value: idToText(stored.id), label: stored.name }, ...options] : options
}

/**
 * The time zone a new event starts with: the time zone of the browser. The API lists Windows names (`sys.time_zone_info`, for example
 * `Afghanistan Standard Time`) while a browser reports an IANA name (`Asia/Kabul`), so the browser's long English name (`Afghanistan Time`,
 * `Pacific Daylight Time`) is turned into the Windows form (`Afghanistan Standard Time`, `Pacific Standard Time`) and looked up in the list; when
 * neither form is in the list the form falls back to UTC when the list holds it, else none (the person must choose; the form never sends a zone
 * the person did not see). The match is by name, so a zone whose English names differ in the two systems still falls back to UTC.
 */
export const defaultTimeZone = (names: readonly string[] | undefined): string => {
  const list = names ?? []
  const options = Intl.DateTimeFormat('en-US', { timeZoneName: 'long' })
  const browserZone = options.resolvedOptions().timeZone
  if (list.includes(browserZone)) return browserZone
  const longName = options.formatToParts(new Date()).find((part) => part.type === 'timeZoneName')?.value ?? ''
  const standard = longName.replace(' Daylight ', ' Standard ')
  const windowsName = standard.includes(' Standard ') ? standard : standard.replace(/ Time$/, ' Standard Time')
  const match = [longName, standard, windowsName].find((candidate) => candidate !== '' && list.includes(candidate))
  if (match !== undefined) return match
  return list.includes(UTC_TIME_ZONE) ? UTC_TIME_ZONE : ''
}

/**
 * The id (as text) of the status of every new event: the system status Planned; when the parish has none keyed (an organization seeded before the keys, or one that renamed it),
 * the status named Planned, else the first status that is not Completed or Cancelled. Empty only when the parish has no status at all.
 */
export const plannedStatusId = (statuses: readonly EventStatusOption[]): string => {
  const planned = statuses.find((status) => status.systemKey === EVENT_STATUS_KEYS.planned)
    ?? statuses.find((status) => status.name.toLowerCase() === 'planned')
    ?? statuses.find((status) => status.systemKey !== EVENT_STATUS_KEYS.completed && status.systemKey !== EVENT_STATUS_KEYS.cancelled && status.name.toLowerCase() !== EVENT_STATUS_CANCELLED)
  return planned === undefined ? '' : idToText(planned.id)
}

/** A new form: nothing typed, offline, no fund raising. */
export const emptyEvent = (timeZoneId = '', currencyCode = '', statusId = ''): EventFormValues => ({
  name: '',
  description: '',
  modeOfEvent: EVENT_MODES.offline,
  startDate: '',
  startTime: '',
  endDate: '',
  endTime: '',
  timeZoneId,
  currencyCode,
  isFundRaising: false,
  isGlobalShare: false,
  locationId: '',
  meetingLink: '',
  categoryId: '',
  eventTypeId: null,
  statusId,
  coordinatorUserId: '',
  contactIds: [],
  checklistEnabled: true,
  budgetEnabled: true,
  donationEnabled: true,
  inKindGiftsEnabled: true,
  registrationFormEnabled: true,
  discountsEnabled: true,
  sponsorsEnabled: true,
  speakersEnabled: true,
  photoGalleryEnabled: true,
  greeting1: '',
  greeting2: '',
})

/** Fills the edit form from the API event. */
export const toFormValues = (event: EventDetail): EventFormValues => ({
  name: event.name,
  description: event.description,
  modeOfEvent: String(event.modeOfEvent),
  numberOfParticipants: event.numberOfParticipants,
  startDate: event.startDate,
  startTime: event.startTime,
  endDate: event.endDate,
  endTime: event.endTime,
  timeZoneId: event.timeZoneId,
  currencyCode: event.currencyCode ?? '',
  isFundRaising: event.isFundRaising,
  targetAmount: event.targetAmount ?? undefined,
  isGlobalShare: event.isGlobalShare,
  locationId: idToText(event.locationId),
  meetingLink: event.meetingLink ?? '',
  categoryId: idToText(event.categoryId),
  eventTypeId: event.eventTypeId === null ? null : idToText(event.eventTypeId),
  statusId: idToText(event.statusId),
  coordinatorUserId: idToText(event.coordinatorUserId),
  contactIds: [],
  checklistEnabled: true,
  budgetEnabled: true,
  donationEnabled: true,
  inKindGiftsEnabled: true,
  registrationFormEnabled: true,
  discountsEnabled: true,
  sponsorsEnabled: true,
  speakersEnabled: true,
  photoGalleryEnabled: true,
  greeting1: stripGreetingLabel(event.greeting1),
  greeting2: stripGreetingLabel(event.greeting2),
})

/**
 * The body of an add or an update from the form values. The validated form always holds the required numbers and ids, so the fallbacks here are
 * never used; a switch that is off sends no amount.
 */
export const toInput = (values: EventFormValues, statusId?: number): EventInput => ({
  name: values.name.trim(),
  description: values.description.trim(),
  modeOfEvent: toPositiveInt(values.modeOfEvent) ?? 0,
  numberOfParticipants: values.numberOfParticipants ?? 0,
  startDate: values.startDate,
  startTime: values.startTime,
  endDate: values.endDate,
  endTime: values.endTime,
  timeZoneId: values.timeZoneId,
  currencyCode: values.currencyCode,
  isFundRaising: values.isFundRaising,
  targetAmount: values.isFundRaising ? (values.targetAmount ?? null) : null,
  isGlobalShare: values.isGlobalShare,
  locationId: values.modeOfEvent === EVENT_MODES.online ? null : (toPositiveInt(values.locationId) ?? 0),
  meetingLink: values.meetingLink.trim() === '' ? null : values.meetingLink.trim(),
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  eventTypeId: toPositiveInt(values.eventTypeId) ?? null,
  statusId: statusId ?? toPositiveInt(values.statusId) ?? 0,
  coordinatorUserId: toPositiveInt(values.coordinatorUserId) ?? 0,
})

/** Legacy greetings were stored with a field label in front ("Headline : ..."); only the text the person wrote is kept (QA D06). */
export const stripGreetingLabel = (text: string | null | undefined): string => (text ?? '').replace(/^\s*(?:headline|message)\s*:\s*/i, '').trim()

/** The body of the greetings save: the trimmed texts of the event form, without a legacy label prefix. */
export const toGreetingsInput = (values: EventGreetingsFormValues): EventGreetingsInput => ({
  greeting1: stripGreetingLabel(values.greeting1),
  greeting2: stripGreetingLabel(values.greeting2),
})


/** Where the view page of an event was opened from, as it travels in the router state (`{ from: '/events-calendar' }`): the page it returns to and the label of its Back button. */
export interface EventOrigin {
  path: string
  label: string
}

/** The pages that open an event and the Back button each one gets; any other value falls back to the event list. */
const EVENT_ORIGINS: readonly EventOrigin[] = [
  { path: '/events-calendar', label: 'Back To Events Calendar' },
  { path: '/', label: 'Back To Dashboard' },
]

/** The origin named in the router state of the view page, or the event list. */
export const toEventOrigin = (state: unknown): EventOrigin => {
  const from = (state as { from?: unknown } | null | undefined)?.from
  return EVENT_ORIGINS.find((origin) => origin.path === from) ?? { path: '/events', label: 'Back To Events' }
}

/** The phases the API computes from the dates (`EventListRow.phase`); only an Upcoming event can be edited or deleted (the legacy rule, enforced by the API too). */
export const EVENT_PHASE = Object.freeze({ upcoming: 'Upcoming' } as const)

/** True when the event can still be deleted: it is not Completed and it has not started. */
export const canEditEvent = (event: Pick<EventListRow, 'isCompleted' | 'phase'>): boolean => !event.isCompleted && event.phase === EVENT_PHASE.upcoming
/** True when the event can be edited: it is not Completed (an event that has started can still be edited; only an upcoming one can be deleted). */
export const canEditEventDetails = (event: Pick<EventListRow, 'isCompleted'>): boolean => !event.isCompleted
/** True when the grid row shows the Edit action: only an event whose status is Planned (not Ongoing, Completed, Cancelled or another status). */
export const canEditPlannedEvent = (event: Pick<EventListRow, 'isCompleted' | 'statusName'>): boolean => canEditEventDetails(event) && event.statusName.trim().toLowerCase() === 'planned'

/** The status names of the event life cycle, in order; any other status of the parish follows them, and Cancelled is always last (it is a separate, destructive action). */
export const EVENT_STATUS_ORDER = Object.freeze(['planned', 'ongoing', 'completed'] as const)

/** The life-cycle keys of the status rows (`Event.SupportData.SystemKey`, script 151): Completed locks the event, Cancelled is a manual choice, Planned and Ongoing follow the dates. */
export const EVENT_STATUS_KEYS = Object.freeze({ completed: 1, planned: 2, ongoing: 3, cancelled: 4 } as const)

/** The name of the Cancelled status (compared in lower case). */
export const EVENT_STATUS_CANCELLED = 'cancelled'

/** Orders the statuses of the parish by the life cycle (Planned, Ongoing, Completed, the others by name) with Cancelled last. */
export const orderStatuses = <T extends EventLookup>(statuses: T[]): T[] => {
  const rank = (name: string): number => {
    const key = name.toLowerCase()
    if (key === EVENT_STATUS_CANCELLED) return 1000
    const index = (EVENT_STATUS_ORDER as readonly string[]).indexOf(key)
    return index === -1 ? 100 : index
  }
  return [...statuses].sort((a, b) => rank(a.name) - rank(b.name) || a.name.localeCompare(b.name))
}

/** True when the start of the event (its own date and time) is not after now on the clock of this device: the Copy action then moves the copy forward to a future date (the API decides on its own clock). */
export const eventHasStarted = (schedule: Pick<EventSchedule, 'startDate' | 'startTime'>): boolean => new Date(toLocalDateTime(schedule.startDate, schedule.startTime)).getTime() <= Date.now()

/** True when the end of the event (its own date and time) is before now on the clock of this device: such an event cannot be reopened, its dates keep it Completed. */
export const eventHasEnded = (schedule: Pick<EventSchedule, 'endDate' | 'endTime'>): boolean => new Date(toLocalDateTime(schedule.endDate, schedule.endTime)).getTime() < Date.now()

/**
 * The manual status moves an event offers from its current status: Ongoing never is a choice, and Planned is only the way back (Reopen) from Completed or Cancelled, because Planned and Ongoing follow the dates.
 * A Completed event offers Reopen only (it cannot be cancelled or moved to another status); an Ongoing event offers Complete but not Cancel Event; a Planned event offers Ongoing and Cancel Event only. `ended` (the end has passed) takes Reopen away. A current status that is not among the parish statuses is treated as a manual one, so Reopen is offered.
 */
export const statusMovesOf = (statuses: EventStatusOption[], currentStatusId: number | undefined, ended = false): EventStatusOption[] => {
  const ordered = orderStatuses(statuses).filter((status) => !(ended && status.systemKey === EVENT_STATUS_KEYS.planned))
  const stored = ordered.find((status) => status.id === currentStatusId)
  const isAutomatic = stored?.systemKey === EVENT_STATUS_KEYS.planned || stored?.systemKey === EVENT_STATUS_KEYS.ongoing
  const isCompleted = stored?.systemKey === EVENT_STATUS_KEYS.completed
  const isOngoing = stored?.systemKey === EVENT_STATUS_KEYS.ongoing
  if (stored?.systemKey === EVENT_STATUS_KEYS.planned) return ordered.filter((status) => status.systemKey === EVENT_STATUS_KEYS.ongoing || status.systemKey === EVENT_STATUS_KEYS.cancelled)
  return ordered.filter((status) => status.id !== currentStatusId && status.systemKey !== EVENT_STATUS_KEYS.ongoing && (status.systemKey !== EVENT_STATUS_KEYS.planned || !isAutomatic) && !(isCompleted && status.systemKey !== EVENT_STATUS_KEYS.planned) && !(isOngoing && status.systemKey === EVENT_STATUS_KEYS.cancelled))
}

/** The id of the parish status a list row shows (the list gives the status name only), or undefined when no status has that name. */
export const statusIdOfName = (statuses: EventStatusOption[], statusName: string): number | undefined => statuses.find((status) => status.name.toLowerCase() === statusName.toLowerCase())?.id

/** The button text of a status move: Planned is Reopen, Completed is Complete, Cancelled is Cancel Event, any other status keeps its name. */
export const statusMoveLabel = (status: EventStatusOption): string =>
  status.systemKey === EVENT_STATUS_KEYS.planned ? 'Reopen' : status.systemKey === EVENT_STATUS_KEYS.completed ? 'Complete' : status.systemKey === EVENT_STATUS_KEYS.cancelled ? 'Cancel Event' : status.name

/** An event that runs longer than this many days gets a warning on the form (the dates are most likely a typo); the save is not blocked. */
export const EVENT_LONG_DURATION_DAYS = 14

const MS_PER_DAY = 86_400_000

/**
 * The length of the schedule as text ("2 days 8 hours"), or `undefined` while a date or time is missing or the end is not after the start; `isLong` is true above
 * `EVENT_LONG_DURATION_DAYS`. The dates and times are of the event's own clock, so the difference needs no time zone.
 */
export const describeEventDuration = (schedule: Pick<EventSchedule, 'startDate' | 'startTime' | 'endDate' | 'endTime'>): { text: string; isLong: boolean } | undefined => {
  if (schedule.startDate === '' || schedule.startTime === '' || schedule.endDate === '' || schedule.endTime === '') return undefined
  const minutes = Math.round((new Date(toLocalDateTime(schedule.endDate, schedule.endTime)).getTime() - new Date(toLocalDateTime(schedule.startDate, schedule.startTime)).getTime()) / 60_000)
  if (!Number.isFinite(minutes) || minutes <= 0) return undefined
  const days = Math.floor(minutes / 1440)
  const hours = Math.floor((minutes % 1440) / 60)
  const rest = minutes % 60
  const parts = [
    days > 0 ? `${String(days)} ${days === 1 ? 'Day' : 'Days'}` : '',
    hours > 0 ? `${String(hours)} ${hours === 1 ? 'Hour' : 'Hours'}` : '',
    days === 0 && rest > 0 ? `${String(rest)} Min` : '',
  ].filter((part) => part !== '')
  return { text: parts.join(' '), isLong: minutes * 60_000 > EVENT_LONG_DURATION_DAYS * MS_PER_DAY }
}
