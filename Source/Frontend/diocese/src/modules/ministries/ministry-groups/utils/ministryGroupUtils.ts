import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'

/** The page title and toast title of the Groups screens. */
export const MINISTRY_GROUP_TITLE = 'Ministry Groups'

/** The routes of the Groups screens (rule F-22): the list (also the menu route that carries the feature right) and the details of one group (the id in `location.state`). */
export const MINISTRY_GROUP_PATHS = Object.freeze({ list: '/ministry-groups', view: '/view-ministry-group' } as const)

/** The four kinds of body a group can be, by the API's `kind` code, with the route where a leader edits that body (the ministry screens of the Council, Commissions, Associations and Communities menu). */
const GROUP_KINDS: Readonly<Record<number, { label: string; editPath: string }>> = Object.freeze({
  1: { label: 'Association', editPath: '/edit-association' },
  2: { label: 'Council', editPath: '/edit-council' },
  3: { label: 'Commission', editPath: '/edit-commission' },
  4: { label: 'Community', editPath: '/edit-community' },
})

/** The word for a kind code ("Council"); `''` for a code that is not one of the four. */
export const groupKindLabel = (kind: number): string => GROUP_KINDS[kind]?.label ?? ''

/** The route where a leader edits a body of the kind, or `undefined` for a code that is not one of the four. */
export const groupEditPath = (kind: number): string | undefined => GROUP_KINDS[kind]?.editPath

/** The status of a body, as the Status column shows it. */
export const groupStatusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The status of a member by the API's code: 1 Active, 2 Inactive, 3 Exit (`''` for any other code). */
export const memberStatusLabel = (status: number): string => (status === 1 ? 'Active' : status === 2 ? 'Inactive' : status === 3 ? 'Exit' : '')

/** The badge tone of a member status: Active green, Exit red, every other neutral. */
export const memberStatusTone = (status: number): 'success' | 'danger' | 'neutral' => (status === 1 ? 'success' : status === 3 ? 'danger' : 'neutral')

/** The status of an activity by the API's code, 1 Planned to 6 Cancelled (`''` for any other code). */
export const activityStatusLabel = (status: number): string =>
  (['Planned', 'Pending', 'In Progress', 'Completed', 'Postponed', 'Cancelled'] as const)[status - 1] ?? ''

/** The id the details screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const groupIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query of a group grid from the table state: the page, the sort and the search. */
export const toGroupQuery = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})
