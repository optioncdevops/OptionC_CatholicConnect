import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { TabItem } from '@app/components/ui'
import type { MenuEntry } from '@app/types/session'
import { emptyToUndefined, idToText, toPascalCase, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Coordinator,
  CoordinatorQuery,
  EventDetail,
  EventModuleRule,
  EventModuleSwitches,
  EventFormValues,
  EventGreetingsFormValues,
  EventGreetingsInput,
  EventInput,
  EventListRow,
  EventListSummaryRow,
  EventLookup,
  EventQuery,
  EventTab,
  EventTabKey,
  EventTabValue,
} from '../types/Event.types'

/** The four tabs of the event list, in the order shown. */
export const EVENT_TABS: readonly EventTab[] = [
  { key: 'all', label: 'All', value: 0 },
  { key: 'ongoing', label: 'Ongoing', value: 1 },
  { key: 'upcoming', label: 'Upcoming', value: 2 },
  { key: 'past', label: 'Past', value: 3 },
]

/** The tab the list opens on (the legacy list opened on the ongoing events). */
export const DEFAULT_EVENT_TAB: EventTabKey = 'ongoing'

/** The name of Coordinated Universal Time in the time zone list. */
const UTC_TIME_ZONE = 'UTC'

/** The largest page the API serves (backend rule 0.28): the coordinator search asks for pages of at most this size. */
export const COORDINATOR_PAGE_SIZE = 25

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
export const targetAmountText = (event: EventDetail): string => (event.targetAmount === null ? '' : [event.currencyCode ?? '', String(event.targetAmount)].join(' ').trim())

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
 * The time zone a new event starts with: the time zone of the browser when the list of the API holds it, else UTC when the list holds that, else
 * none (the person must choose; the form never sends a zone the person did not see). The API lists Windows names (`sys.time_zone_info`), so a
 * browser name such as `Europe/Paris` finds no match there and the form falls back to UTC.
 */
export const defaultTimeZone = (names: readonly string[] | undefined): string => {
  const list = names ?? []
  const browserZone = Intl.DateTimeFormat().resolvedOptions().timeZone
  if (list.includes(browserZone)) return browserZone
  return list.includes(UTC_TIME_ZONE) ? UTC_TIME_ZONE : ''
}

/** A new form: nothing typed, offline, no fund raising, no volunteers. */
export const emptyEvent = (timeZoneId = ''): EventFormValues => ({
  name: '',
  description: '',
  modeOfEvent: EVENT_MODES.offline,
  tags: '',
  startDate: '',
  startTime: '',
  endDate: '',
  endTime: '',
  timeZoneId,
  isFundRaising: false,
  isVolunteerRequired: false,
  isGlobalShare: false,
  locationId: '',
  categoryId: '',
  eventTypeId: null,
  statusId: '',
  coordinatorUserId: '',
  greeting1: '',
  greeting2: '',
})

/** Fills the edit form from the API event. */
export const toFormValues = (event: EventDetail): EventFormValues => ({
  name: event.name,
  description: event.description,
  modeOfEvent: String(event.modeOfEvent),
  numberOfParticipants: event.numberOfParticipants,
  tags: event.tags ?? '',
  startDate: event.startDate,
  startTime: event.startTime,
  endDate: event.endDate,
  endTime: event.endTime,
  timeZoneId: event.timeZoneId,
  isFundRaising: event.isFundRaising,
  targetAmount: event.targetAmount ?? undefined,
  isVolunteerRequired: event.isVolunteerRequired,
  maxVolunteers: event.isVolunteerRequired ? event.maxVolunteers : undefined,
  isGlobalShare: event.isGlobalShare,
  locationId: idToText(event.locationId),
  categoryId: idToText(event.categoryId),
  eventTypeId: event.eventTypeId === null ? null : idToText(event.eventTypeId),
  statusId: idToText(event.statusId),
  coordinatorUserId: idToText(event.coordinatorUserId),
  greeting1: event.greeting1 ?? '',
  greeting2: event.greeting2 ?? '',
})

/**
 * The body of an add or an update from the form values. The validated form always holds the required numbers and ids, so the fallbacks here are
 * never used; a switch that is off sends no amount and no volunteers (0), as the API rules expect.
 */
export const toInput = (values: EventFormValues, statusId?: number): EventInput => ({
  name: values.name.trim(),
  description: values.description.trim(),
  modeOfEvent: toPositiveInt(values.modeOfEvent) ?? 0,
  numberOfParticipants: values.numberOfParticipants ?? 0,
  tags: emptyToUndefined(values.tags) ?? null,
  startDate: values.startDate,
  startTime: values.startTime,
  endDate: values.endDate,
  endTime: values.endTime,
  timeZoneId: values.timeZoneId,
  isFundRaising: values.isFundRaising,
  targetAmount: values.isFundRaising ? (values.targetAmount ?? null) : null,
  isVolunteerRequired: values.isVolunteerRequired,
  maxVolunteers: values.isVolunteerRequired ? (values.maxVolunteers ?? 0) : 0,
  isGlobalShare: values.isGlobalShare,
  locationId: toPositiveInt(values.locationId) ?? 0,
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  eventTypeId: toPositiveInt(values.eventTypeId) ?? null,
  statusId: statusId ?? toPositiveInt(values.statusId) ?? 0,
  coordinatorUserId: toPositiveInt(values.coordinatorUserId) ?? 0,
})

/** The body of the greetings save: the trimmed texts of the event form. */
export const toGreetingsInput = (values: EventGreetingsFormValues): EventGreetingsInput => ({ greeting1: values.greeting1.trim(), greeting2: values.greeting2.trim() })

/** The first tab of the edit page: the event form itself. */
export const BASIC_INFO_TAB = 'basic-info'

/** `ModeOfEvent` of an online event. */
const ONLINE_EVENT = 1

/**
 * The pages behind the nine switches of Event Settings, in the order of that page, with the rule of the legacy event menu
 * (`_GetEventMenuNavaigation.cshtml`, `GetSettingsHideShow()`): a page by its switch, Donations also for a fund-raising event, Tickets by the
 * Registration Form switch (the API checks that one for the tickets), Live Streaming (no switch) for an online event that is not completed.
 */
export const EVENT_MODULE_RULES: readonly EventModuleRule[] = [
  { path: '/checklist', shown: (_event, switches) => switches.checklistEnabled },
  { path: '/budgets', shown: (_event, switches) => switches.budgetEnabled },
  { path: '/donations', shown: (event, switches) => event.isFundRaising || switches.donationEnabled },
  { path: '/in-kind-gifts', shown: (_event, switches) => switches.inKindGiftsEnabled },
  { path: '/registration-form', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/tickets', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/discounts', shown: (_event, switches) => switches.discountsEnabled },
  { path: '/sponsors', shown: (_event, switches) => switches.sponsorsEnabled },
  { path: '/speakers', shown: (_event, switches) => switches.speakersEnabled },
  { path: '/photo-gallery', shown: (_event, switches) => switches.photoGalleryEnabled },
  { path: '/live-streaming', shown: (event) => event.modeOfEvent === ONLINE_EVENT && !event.isCompleted },
]

/**
 * The tabs of the edit page: Event Basic Info first, then one tab per page whose switch is on for the event and that the role may open (the
 * session menu holds it), in the order of Event Settings, titled as in the menu. Without the switches (still loading) only Event Basic Info.
 */
export const toEventPageTabs = (event: EventDetail, switches: EventModuleSwitches | undefined, menu: readonly MenuEntry[]): TabItem[] => [
  { key: BASIC_INFO_TAB, id: 'tabEventBasicInfo', label: 'Event Basic Info' },
  ...(switches
    ? EVENT_MODULE_RULES.flatMap((rule) => {
      const entry = menu.find((item) => item.kind !== 0 && item.routePath === rule.path)
      return entry && rule.shown(event, switches) ? [{ key: rule.path, id: `tabEvent${toPascalCase(rule.path)}`, label: entry.title }] : []
    })
    : []),
]

/** The address of a module page opened on the event (`/checklist?eventId=12`). */
export const eventModuleLink = (path: string, eventId: number): string => `${path}?eventId=${idToText(eventId)}`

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

/** True when the event can still be edited or deleted: it is not Completed and it has not started. */
export const canEditEvent = (event: Pick<EventListRow, 'isCompleted' | 'phase'>): boolean => !event.isCompleted && event.phase === EVENT_PHASE.upcoming
