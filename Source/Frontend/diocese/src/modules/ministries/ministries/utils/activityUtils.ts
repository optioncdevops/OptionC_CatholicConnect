import { isoDatePart, isoTimePart, joinDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Activity, ActivityFormValues, ActivityInput, ActivityPersonOption } from '../types/Activity.types'
import { ACTIVITY_STATUS_OPTIONS } from '../validators/Activity.validator'
import { MINISTRY_KINDS, type MinistryKindConfig, type MinistryKindKey } from './ministryUtils'

/** The five owners of an activity: the four ministry bodies and a program. */
export type ActivityOwnerKey = MinistryKindKey | 'program'

/**
 * What the Activities and Minutes Of Meeting tabs need to know about their owner: the two API controllers (a program has no minutes), the list route that carries the feature right
 * and the edit route the screens return to, the page title of the owner and the word that builds control ids. One table (`ACTIVITY_OWNERS`) holds the five.
 */
export interface ActivityOwnerConfig {
  key: ActivityOwnerKey
  /** The Diocese API controller of the activities of this owner (`CouncilActivity`, ..., `ProgramActivity`). */
  activityController: string
  /** The Diocese API controller of the minutes of meeting, or `undefined` for a program. */
  meetingController: string | undefined
  /** The owner's list route, which is also the menu route that carries the feature right. */
  listPath: string
  /** The owner's edit route: the screens return to it with `{ id, tab }` in the state. */
  editPath: string
  /** The owner's page title ("Council Details"), the title of the toasts of its tabs. */
  title: string
  /** The owner's singular label ("Council"), used in ids. */
  label: string
  /** The owner in running text ("council"). */
  noun: string
}

const ownerOfKind = (kind: MinistryKindConfig): ActivityOwnerConfig => ({
  key: kind.key,
  activityController: `${kind.controller}Activity`,
  meetingController: `${kind.controller}Meeting`,
  listPath: kind.paths.list,
  editPath: kind.paths.edit,
  title: kind.title,
  label: kind.label,
  noun: kind.noun,
})

/** The program as the owner of activities. */
export const PROGRAM_OWNER: ActivityOwnerConfig = Object.freeze({
  key: 'program',
  activityController: 'ProgramActivity',
  meetingController: undefined,
  listPath: '/programs',
  editPath: '/edit-program',
  title: 'Program Details',
  label: 'Program',
  noun: 'program',
})

/** The five owners in the order of the menu (Council, Commissions, Associations, Communities, Programs). */
export const ACTIVITY_OWNERS: readonly ActivityOwnerConfig[] = Object.freeze([...MINISTRY_KINDS.map(ownerOfKind), PROGRAM_OWNER])

/** The owner with the key, or `undefined` for a key the table does not know. */
export const activityOwnerFromKey = (key: unknown): ActivityOwnerConfig | undefined => ACTIVITY_OWNERS.find((owner) => owner.key === key)

/** The page title and toast title of the activity add and edit screen. */
export const ACTIVITY_TITLE = 'Activity Details'

/** The routes of the activity screens (rule F-22): the identity travels in `location.state` (`ActivityLocationState`). */
export const ACTIVITY_PATHS = Object.freeze({ add: '/add-activity', edit: '/edit-activity' } as const)

/** What the activity screens receive in `location.state`: the owner and its id, and the activity id on an edit. */
export interface ActivityLocationState {
  owner: ActivityOwnerConfig
  ownerId: number
  id?: number
}

/** The state of an activity screen from `location.state`, or `undefined` when it does not hold a known owner and a positive owner id (and a positive id when one is given). */
export const activityStateFromLocation = (state: unknown): ActivityLocationState | undefined => {
  if (typeof state !== 'object' || state === null || !('owner' in state) || !('ownerId' in state)) return undefined
  const owner = activityOwnerFromKey(state.owner)
  const ownerId = typeof state.ownerId === 'number' ? toPositiveInt(String(state.ownerId)) : undefined
  if (!owner || ownerId === undefined) return undefined
  if (!('id' in state) || state.id === undefined) return { owner, ownerId }
  const id = typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
  return id === undefined ? undefined : { owner, ownerId, id }
}

/** The text of an activity status code (`''` for a code the select does not know). */
export const activityStatusLabel = (status: string | number): string => ACTIVITY_STATUS_OPTIONS.find((option) => option.value === String(status))?.label ?? ''

/** The badge tone of an activity status: Completed (4) green, Cancelled (6) red, every other neutral. */
export const activityStatusTone = (status: number): 'success' | 'danger' | 'neutral' => (status === 4 ? 'success' : status === 6 ? 'danger' : 'neutral')

/** A new activity form: Planned, starting today, every number empty, nobody heading it. */
export const emptyActivity = (): ActivityFormValues => ({
  title: '',
  startDate: todayIsoDate(),
  startTime: '',
  status: '1',
  objective: '',
  sponsoredBy: '',
  participantsMen: undefined,
  participantsWomen: undefined,
  participantsChildren: undefined,
  expenses: undefined,
  resultsAchieved: '',
  organizerIds: [],
})

/** Fills the edit form from the API record: the date and the time come apart, the ids become the text of the select, a missing text an empty field. */
export const toActivityFormValues = (activity: Activity): ActivityFormValues => ({
  title: activity.title,
  startDate: isoDatePart(activity.startsAt),
  startTime: isoTimePart(activity.startsAt),
  status: String(activity.status),
  objective: activity.objective ?? '',
  sponsoredBy: activity.sponsoredBy ?? '',
  participantsMen: activity.participantsMen,
  participantsWomen: activity.participantsWomen,
  participantsChildren: activity.participantsChildren,
  expenses: activity.expenses,
  resultsAchieved: activity.resultsAchieved ?? '',
  organizerIds: activity.organizers.map((organizer) => idToText(organizer.userId)),
})

/** The body of an add or update call: the date and the time join into one date-time, an empty text becomes `null`, the organizer ids become numbers. */
export const toActivityInput = (values: ActivityFormValues): ActivityInput => ({
  title: values.title.trim(),
  startsAt: joinDateTime(values.startDate, values.startTime),
  status: toPositiveInt(values.status) ?? 0,
  objective: emptyToUndefined(values.objective) ?? null,
  sponsoredBy: emptyToUndefined(values.sponsoredBy) ?? null,
  participantsMen: values.participantsMen ?? 0,
  participantsWomen: values.participantsWomen ?? 0,
  participantsChildren: values.participantsChildren ?? 0,
  expenses: values.expenses ?? 0,
  resultsAchieved: emptyToUndefined(values.resultsAchieved) ?? null,
  organizerIds: values.organizerIds.flatMap((id) => toPositiveInt(id) ?? []),
})

/** The people of the organizer select as options ("Name (Group)"); the organizers already chosen stay in the list even when the typed search no longer finds them. */
export const toOrganizerOptions = (people: readonly ActivityPersonOption[], chosen: readonly { userId: number; name: string }[]) => {
  const options = people.map((person) => ({ value: idToText(person.id), label: person.personGroup ? `${person.name} (${person.personGroup})` : person.name }))
  const missing = chosen.filter((organizer) => !options.some((option) => option.value === idToText(organizer.userId))).map((organizer) => ({ value: idToText(organizer.userId), label: organizer.name }))
  return [...missing, ...options]
}
