import type { TableState } from '@app/components/dataTable'
import { isoDatePart, toInputDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Activity, ActivityBaseInput, ActivityFormValues, ActivityInput, ActivityKind, ActivityQuery, ActivityRouteState, ActivityTabKey, ActivityTabTarget, ActivityUpdateInput,
} from '../types/Activity.types'

/** What a parent kind fixes: the API controller, its number in the API and the page whose right applies (P44). */
export interface ActivityParentConfig {
  controller: 'Activity' | 'CouncilActivity' | 'AssociationActivity' | 'CommunityActivity' | 'ProgramActivity'
  apiKind: number
  /** The menu route of the parent page: its right governs the activities (and its list is where the parent is chosen). */
  menuPath: string
  /** The edit route of the parent: the Details tab (owner request 2026-12-22); none for the church. */
  editPath: string | null
  /** The parent has minutes of meeting, so its tab strip shows Meetings (councils, associations and communities). */
  hasMeetings: boolean
}

/** The five parents (legacy activity types -1, 2, 1, 4, 6; commission, institute and institution are not offered, decision P43; base community removed 2026-12-08, script 851). */
export const ACTIVITY_PARENTS: Readonly<Record<ActivityKind, ActivityParentConfig>> = Object.freeze({
  church: { controller: 'Activity', apiKind: 0, menuPath: '/activities', editPath: null, hasMeetings: false },
  association: { controller: 'AssociationActivity', apiKind: 1, menuPath: '/associations', editPath: '/edit-association', hasMeetings: true },
  council: { controller: 'CouncilActivity', apiKind: 2, menuPath: '/councils', editPath: '/edit-council', hasMeetings: true },
  community: { controller: 'CommunityActivity', apiKind: 4, menuPath: '/communities', editPath: '/edit-community', hasMeetings: true },
  program: { controller: 'ProgramActivity', apiKind: 6, menuPath: '/programs', editPath: '/edit-program', hasMeetings: false },
})

const KINDS = Object.keys(ACTIVITY_PARENTS) as ActivityKind[]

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

/** The label of an activity whose day has passed while it is still planned or pending. */
export const ACTIVITY_OVERDUE_LABEL = 'Overdue'

/** True when the day of the activity has passed and its saved status is still Planned (1) or Pending (2). The whole day counts, so an activity of today is never overdue; the saved status is not changed. */
export const isOverdueActivity = (activity: { startsAt: string; status: number | null }): boolean => {
  const day = isoDatePart(activity.startsAt)
  return (activity.status === 1 || activity.status === 2) && day !== '' && day < todayIsoDate()
}

/** The status of a list row as text, for an export: the saved status, with the overdue label after it. */
export const activityRowStatusText = (activity: { startsAt: string; status: number | null }): string =>
  isOverdueActivity(activity) ? `${activityStatusText(activity.status)}, ${ACTIVITY_OVERDUE_LABEL}` : activityStatusText(activity.status)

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

/** The tabs of one council, association, community or program, in their order; the same strip as on its edit page (owner request 2026-12-22). A program has no Meetings tab. */
export const activityTabs = (kind: ActivityKind): { key: ActivityTabKey; id: string; label: string }[] => [
  { key: 'details', id: 'tabDetails', label: 'Details' },
  ...(ACTIVITY_PARENTS[kind].hasMeetings ? [{ key: 'meetings' as const, id: 'tabMeetings', label: 'Meetings' }] : []),
  { key: 'activities', id: 'tabActivities', label: 'Activities' },
]

/** The route and state a tab of one parent opens: Details its edit form, Meetings `/ministry-meetings`, Activities `/parent-activities`; the church has no tabs. */
export const activityTabTarget = (kind: ActivityKind, parentId: number, key: ActivityTabKey): ActivityTabTarget => {
  const editPath = ACTIVITY_PARENTS[kind].editPath
  if (key === 'details' && editPath !== null) return { path: editPath, state: { id: parentId } }
  if (key === 'meetings') return { path: '/ministry-meetings', state: { kind, ministryId: parentId } }
  return { path: '/parent-activities', state: { kind, parentId } }
}
