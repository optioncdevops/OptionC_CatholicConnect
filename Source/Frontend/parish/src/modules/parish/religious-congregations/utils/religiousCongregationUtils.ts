import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { ParishCongregationQuery } from '../types/ReligiousCongregation.types'

/** A fixed value and its label. */
interface ValueLabel {
  readonly value: string
  readonly label: string
}

/** The congregation type (`dbo.Congregation.CongregationType`): the Type filter and column. */
export const CONGREGATION_TYPE_OPTIONS = Object.freeze([{ value: '1', label: 'Men' }, { value: '2', label: 'Women' }] as const)

/** The parish link of a congregation (`dbo.CongregationParish.LinkKind`, RC13). */
export const LINK_KIND_OPTIONS = Object.freeze([{ value: '1', label: 'Serves In' }, { value: '2', label: 'Entrusted' }] as const)

/** The canonical right of a congregation. */
export const CANONICAL_RIGHT_OPTIONS = Object.freeze([{ value: '1', label: 'Pontifical' }, { value: '2', label: 'Diocesan' }] as const)

/** The form of a congregation. */
export const INSTITUTE_FORM_OPTIONS = Object.freeze([{ value: '1', label: 'Religious Institute' }, { value: '2', label: 'Society Of Apostolic Life' }] as const)

/** The kinds of assignment that serve in a parish (2 Congregation Work, 3 Parish Institution, 4 Parish Ministry). */
export const SERVING_KIND_OPTIONS = Object.freeze([
  { value: '2', label: 'Congregation Work' },
  { value: '3', label: 'Parish Institution' },
  { value: '4', label: 'Parish Ministry' },
] as const)

/** The status chip of a current assignment (derived by the API). */
export const SERVING_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Current' }, { value: '2', label: 'Ending Soon' }, { value: '3', label: 'Overdue' }] as const)

/** The label of a stored value, or '-' when unknown or empty. */
export const labelOf = (options: readonly ValueLabel[], value: number | null | undefined): string => options.find((option) => option.value === intToText(value))?.label ?? '-'

/** The badge tone of a serving status. */
export const servingStatusTone = (status: number): 'success' | 'warning' | 'danger' => (status === 2 ? 'warning' : status === 3 ? 'danger' : 'success')

/** Clerical or lay, for a men's congregation; '' when unknown. */
export const clericalText = (isClerical: boolean | null): string => (isClerical === null ? '' : isClerical ? 'Clerical' : 'Lay')

/** The name of a congregation with its abbreviation ("Society Of Jesus (SJ)"). */
export const congregationTitle = (row: { congregationName: string; abbreviation: string | null }): string =>
  (row.abbreviation ? `${row.congregationName} (${row.abbreviation})` : row.congregationName)

/** A member's name ("First Last"). */
export const memberName = (row: { firstName: string; lastName: string }): string => joinFilled([row.firstName, row.lastName], ' ')

/** The role of an assignment ("Role (Note)"). */
export const servingRole = (row: { roleName: string; roleNote: string | null }): string => (row.roleNote ? `${row.roleName} (${row.roleNote})` : row.roleName)

/** The query of a tab: the shared paging, search and sort, and the Type filter. */
export const toParishCongregationQuery = (state: TableState, congregationType: string | null): ParishCongregationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  congregationType: toPositiveInt(congregationType),
})
