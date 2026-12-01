import { parseISO } from 'date-fns'
import { addMonths, buildMonthGrid, type CalendarEvent, type CalendarTone } from '@app/components/calendar'
import type { TableState } from '@app/components/dataTable'
import { isoDatePart, toInputDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Activity, ActivityBaseInput, ActivityCalendarRow, ActivityFormValues, ActivityInput, ActivityKind, ActivityQuery, ActivityRouteState, ActivityUpdateInput,
} from '../types/Activity.types'

/** What a parent kind fixes: the API controller, its number in the API, the page whose right applies (P44), the words of the titles and the calendar tone. */
export interface ActivityParentConfig {
  controller: 'Activity' | 'CouncilActivity' | 'AssociationActivity' | 'CommunityActivity' | 'BaseCommunityActivity' | 'ProgramActivity'
  apiKind: number
  /** The menu route of the parent page: its right governs the activities (and its list is where the parent is chosen). */
  menuPath: string
  /** The plural shown in the calendar filter ("Councils"). */
  plural: string
  tone: CalendarTone
}

/** The six parents (legacy activity types -1, 2, 1, 4, 5, 6; commission, institute and institution are not offered, decision P43). */
export const ACTIVITY_PARENTS: Readonly<Record<ActivityKind, ActivityParentConfig>> = Object.freeze({
  church: { controller: 'Activity', apiKind: 0, menuPath: '/activities', plural: 'Church Activities', tone: 'primary' },
  association: { controller: 'AssociationActivity', apiKind: 1, menuPath: '/associations', plural: 'Associations', tone: 'success' },
  council: { controller: 'CouncilActivity', apiKind: 2, menuPath: '/councils', plural: 'Councils', tone: 'warning' },
  community: { controller: 'CommunityActivity', apiKind: 4, menuPath: '/communities', plural: 'Communities', tone: 'danger' },
  baseCommunity: { controller: 'BaseCommunityActivity', apiKind: 5, menuPath: '/base-communities', plural: 'Base Communities', tone: 'neutral' },
  program: { controller: 'ProgramActivity', apiKind: 6, menuPath: '/programs', plural: 'Programs', tone: 'primary' },
})

const KINDS = Object.keys(ACTIVITY_PARENTS) as ActivityKind[]

/** The kind of an API parent number (`ActivityParentKind`), or `undefined` for a number the app does not know. */
export const activityKindOf = (apiKind: number): ActivityKind | undefined => KINDS.find((kind) => ACTIVITY_PARENTS[kind].apiKind === apiKind)

/** The kind filter of the calendar: every kind, or one. */
export const ACTIVITY_KIND_OPTIONS = KINDS.map((kind) => ({ value: kind, label: ACTIVITY_PARENTS[kind].plural }))

const isKind = (value: unknown): value is ActivityKind => typeof value === 'string' && (KINDS as string[]).includes(value)
const positive = (value: unknown): number | undefined => (typeof value === 'number' ? toPositiveInt(String(value)) : undefined)

/**
 * The state the activity screens received (`{ kind, parentId, id }`), or `undefined` when it is missing or broken: every kind but the church needs a parent.
 */
export const activityStateFrom = (state: unknown): ActivityRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state) || !isKind(state.kind)) return undefined
  const parentId = 'parentId' in state ? positive(state.parentId) : undefined
  const id = 'id' in state ? positive(state.id) : undefined
  if (state.kind !== 'church' && parentId === undefined) return undefined
  return { kind: state.kind, parentId, id }
}

/** Where the activity form returns to: the Activities page for the church, else the parent's activities page. */
export const activityListTarget = (state: ActivityRouteState): { path: string; state?: ActivityRouteState } =>
  state.kind === 'church' ? { path: '/activities' } : { path: '/parent-activities', state: { kind: state.kind, parentId: state.parentId } }

/** The query of a grid from the table state and the parent. */
export const toActivityQuery = (parentId: number | undefined, state: TableState): ActivityQuery => ({
  parentId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The status options (legacy order and words; none is "Yet To Start"). */
export const ACTIVITY_STATUS_OPTIONS = [
  { value: '1', label: 'Planned' },
  { value: '2', label: 'Pending' },
  { value: '3', label: 'In Progress' },
  { value: '4', label: 'Completed' },
  { value: '5', label: 'Postponed' },
  { value: '6', label: 'Cancelled' },
] as const

/** The text of a status ("Yet To Start" when there is none). */
export const activityStatusText = (status: number | null): string => ACTIVITY_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? 'Yet To Start'

/** The badge tone of a status: completed green, cancelled red, postponed amber, in progress blue, the rest grey. */
export const activityStatusTone = (status: number | null): 'success' | 'danger' | 'warning' | 'info' | 'neutral' => {
  switch (idToText(status)) {
    case '4': return 'success'
    case '6': return 'danger'
    case '5': return 'warning'
    case '3': return 'info'
    default: return 'neutral'
  }
}

/** The first day of the current month (the calendar's first view). */
export const currentMonth = (): Date => addMonths(parseISO(todayIsoDate()), 0)

/** The first and the last day (`yyyy-MM-dd`) the calendar grid of a month shows (the API reads at most 62 days; a grid spans at most 42). */
export const calendarRange = (month: Date): { fromDate: string; toDate: string } => {
  const days = buildMonthGrid(month).flat()
  return { fromDate: days[0]?.iso ?? '', toDate: days[days.length - 1]?.iso ?? '' }
}

/** The calendar events of the activities, the parent kind as the tone and the parent in the title. */
export const toCalendarEvents = (rows: ActivityCalendarRow[]): CalendarEvent[] =>
  rows.map((row) => {
    const kind = activityKindOf(row.parentKind)
    return { id: row.id, date: isoDatePart(row.startsAt), title: kind === 'church' ? row.title : `${row.title} (${row.parentName})`, tone: kind ? ACTIVITY_PARENTS[kind].tone : 'neutral' }
  })

/** A new form: nothing typed, no status ("Yet To Start"). */
export const emptyActivity = (): ActivityFormValues => ({
  title: '', startsAt: '', status: '', organizerIds: [], scope: '', sponsoredBy: '', participantsMen: '', participantsWomen: '', participantsChildren: '', expenses: '', results: '',
})

const numberText = (value: number | null): string => (value === null ? '' : String(value))

/** Fills the edit form from the API row. */
export const toActivityFormValues = (activity: Activity): ActivityFormValues => ({
  title: activity.title,
  startsAt: toInputDateTime(activity.startsAt),
  status: idToText(activity.status),
  organizerIds: activity.organizers.map((organizer) => idToText(organizer.id)),
  scope: activity.scope ?? '',
  sponsoredBy: activity.sponsoredBy ?? '',
  participantsMen: numberText(activity.participantsMen),
  participantsWomen: numberText(activity.participantsWomen),
  participantsChildren: numberText(activity.participantsChildren),
  expenses: numberText(activity.expenses),
  results: activity.results ?? '',
})

const toBaseInput = (v: ActivityFormValues): ActivityBaseInput => ({
  title: v.title.trim(),
  startsAt: v.startsAt,
  status: toPositiveInt(v.status),
  scope: emptyToUndefined(v.scope),
  sponsoredBy: emptyToUndefined(v.sponsoredBy),
  participantsMen: toNumberOrUndefined(v.participantsMen),
  participantsWomen: toNumberOrUndefined(v.participantsWomen),
  participantsChildren: toNumberOrUndefined(v.participantsChildren),
  expenses: toNumberOrUndefined(v.expenses),
  results: emptyToUndefined(v.results),
  organizerIds: v.organizerIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined),
})

/** The JSON body of an add: the form and the parent (none for the church). */
export const toActivityInput = (parentId: number | undefined, v: ActivityFormValues): ActivityInput => ({ ...toBaseInput(v), parentId })

/** The JSON body of an update: the form and the id (the parent is the row's). */
export const toActivityUpdateInput = (id: number, v: ActivityFormValues): ActivityUpdateInput => ({ ...toBaseInput(v), id })
