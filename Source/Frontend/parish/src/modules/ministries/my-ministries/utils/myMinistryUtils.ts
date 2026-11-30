import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { MyMinistryQuery, MyMinistryRouteState } from '../types/MyMinistry.types'

/** What a ministry kind of the API (1 association, 2 council, 4 community) names: its word on a card and the page whose right allows editing it. */
export interface MyMinistryKindConfig {
  label: string
  /** The list route of the kind (its menu right decides whether Edit is offered). */
  listPath: string
  /** The edit route of the kind (the ministry id travels in `location.state`). */
  editPath: string
}

const KINDS: Readonly<Record<number, MyMinistryKindConfig>> = Object.freeze({
  1: { label: 'Association', listPath: '/associations', editPath: '/edit-association' },
  2: { label: 'Council', listPath: '/councils', editPath: '/edit-council' },
  4: { label: 'Community', listPath: '/communities', editPath: '/edit-community' },
})

const UNKNOWN: MyMinistryKindConfig = { label: 'Group', listPath: '/ministry-groups', editPath: '/ministry-groups' }

/** The word, the list and the edit route of an API ministry kind. */
export const myMinistryKind = (kind: number): MyMinistryKindConfig => KINDS[kind] ?? UNKNOWN

/** The edit form a card opens: the form of the kind for a role with its write right, else the Groups edit form of an office bearer (P64; the API kind number in the state). */
export const editTarget = (ministry: { id: number; kind: number }, canWriteKind: boolean): { path: string; state: { id: number; kind?: number } } =>
  (canWriteKind ? { path: myMinistryKind(ministry.kind).editPath, state: { id: ministry.id } } : { path: '/edit-my-ministry', state: { id: ministry.id, kind: ministry.kind } })

const positive = (value: unknown): number | undefined => (typeof value === 'number' ? toPositiveInt(String(value)) : undefined)

/** The state the detail and the meeting page received (`{ ministryId, meetingId }`), or `undefined` when it is missing or broken. */
export const myMinistryStateFrom = (state: unknown): MyMinistryRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('ministryId' in state)) return undefined
  const ministryId = positive(state.ministryId)
  if (ministryId === undefined) return undefined
  return { ministryId, meetingId: 'meetingId' in state ? positive(state.meetingId) : undefined }
}

/** The query of a grid of the detail from the table state and the ministry. */
export const toMyMinistryQuery = (id: number, state: TableState): MyMinistryQuery => ({
  id,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The text of a member row status. */
export const memberStatusText = (status: number): string => (status === 1 ? 'Active' : status === 2 ? 'Inactive' : 'Exit')

/** The text of an activity status ("Yet To Start" when there is none; the legacy words). */
export const activityStatusText = (status: number | null): string =>
  ['Planned', 'Pending', 'In Progress', 'Completed', 'Postponed', 'Cancelled'][(status ?? 0) - 1] ?? 'Yet To Start'
