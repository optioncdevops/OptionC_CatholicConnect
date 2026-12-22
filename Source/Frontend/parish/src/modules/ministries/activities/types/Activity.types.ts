import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The parents of an activity (`ActivityParentKind`); each has its own controller and the right of its own page (decision P44). */
export type ActivityKind = 'church' | 'association' | 'council' | 'community' | 'program'

/** What the activity screens received in `location.state`: the parent kind, the parent (none for the church) and, on an edit, the activity. */
export interface ActivityRouteState {
  kind: ActivityKind
  parentId?: number
  id?: number
}

/** The query of an activities grid (`GetActivities`); the sort keys the API whitelists are `startsAt` (default, latest first), `title` and `status`. */
export interface ActivityQuery extends PageQuery {
  parentId?: number
}

/** One row of an activities grid (`ActivityListResult`); the status is 1 Planned to 6 Cancelled, or null "Yet To Start". */
export interface ActivityRow {
  id: number
  title: string
  startsAt: string
  status: number | null
  headedBy: string | null
}

/** The columns every activity row shares (`ActivityCalendarResult`, the base of `Activity`); the parent kind is the API number (0 church, 1 association, 2 council, 4 community, 6 program). */
export interface ActivityCalendarRow {
  id: number
  title: string
  startsAt: string
  status: number | null
  parentKind: number
  parentId: number | null
  parentName: string
}

/** An id and a name of a lookup list. */
export interface ActivityLookup {
  id: number
  name: string
}

/** The activity of the edit form (`ActivityResult`). */
export interface Activity extends ActivityCalendarRow {
  parentIsActive: boolean
  scope: string | null
  sponsoredBy: string | null
  participantsMen: number | null
  participantsWomen: number | null
  participantsChildren: number | null
  expenses: number | null
  results: string | null
  organizers: ActivityLookup[]
}

/** The parent and the Headed By choices of the form (`GetActivityOptions`). */
export interface ActivityOptions {
  parent: { name: string; establishedOn: string | null; isActive: boolean }
  headedBy: ActivityLookup[]
}

/** The values of the form: the start as `yyyy-MM-ddTHH:mm` (a native date-time input), the numbers and the status as text, the organisers as id texts. */
export interface ActivityFormValues {
  title: string
  startsAt: string
  status: string
  organizerIds: string[]
  scope: string
  sponsoredBy: string
  participantsMen: string
  participantsWomen: string
  participantsChildren: string
  expenses: string
  results: string
}

/** The columns an add and an update both send (`ActivityBaseDTO`). */
export interface ActivityBaseInput {
  title: string
  startsAt: string
  status?: number
  scope?: string
  sponsoredBy?: string
  participantsMen?: number
  participantsWomen?: number
  participantsChildren?: number
  expenses?: number
  results?: string
  organizerIds: number[]
}

/** The JSON body of `SaveActivity` (`ActivityDTO`); the kind is the controller's, the parish the token's. */
export interface ActivityInput extends ActivityBaseInput {
  parentId?: number
}

/** The JSON body of `UpdateActivity` (`ActivityUpdateDTO`); the parent is the row's. */
export interface ActivityUpdateInput extends ActivityBaseInput {
  id: number
}

/** The tabs of one council, association, community or program (owner request 2026-12-22; the same strip as its edit page): Details, Meetings (not a program) and Activities. */
export type ActivityTabKey = 'details' | 'meetings' | 'activities'

/** Where a tab opens: its route and the `location.state` that names the parent (rule F-22). */
export interface ActivityTabTarget {
  path: string
  state: { id: number } | { kind: ActivityKind; ministryId: number } | { kind: ActivityKind; parentId: number }
}
