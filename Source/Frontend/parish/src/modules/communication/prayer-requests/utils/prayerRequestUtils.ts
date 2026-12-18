import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { emptyToUndefined, intToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { PrayerChainMemberFormValues, PrayerChainMemberInput, PrayerChainQuery, PrayerMemberOption, PrayerMemberQuery, PrayerRequestQuery } from '../types/PrayerRequest.types'

/** The status codes of the API (`PrayerStatus`). */
export const PRAYER_STATUS = Object.freeze({ active: 1, closed: 2, hidden: 3, pending: 4, declined: 5 } as const)

/** The Audience filter (`PrayerAudience`). */
export const AUDIENCE_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: '1', label: 'Parish Prayer Wall' },
  { value: '2', label: 'Prayer Chain Only' },
  { value: '3', label: 'Clergy Only' },
])

/** The Category filter (`PrayerCategory`). */
export const CATEGORY_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: '1', label: 'Healing' },
  { value: '2', label: 'Repose Of The Soul' },
  { value: '3', label: 'Family' },
  { value: '4', label: 'Thanksgiving' },
  { value: '5', label: 'Guidance' },
  { value: '6', label: 'Other' },
])

/** The Status filter (`PrayerStatus`). */
export const STATUS_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: intToText(PRAYER_STATUS.pending), label: 'Pending Approval' },
  { value: intToText(PRAYER_STATUS.active), label: 'Active' },
  { value: intToText(PRAYER_STATUS.closed), label: 'Closed' },
  { value: intToText(PRAYER_STATUS.hidden), label: 'Hidden' },
  { value: intToText(PRAYER_STATUS.declined), label: 'Declined' },
])

/** The three filters of the grid, as the selects keep them ('' is all). */
export interface PrayerRequestFilters {
  audience: string
  category: string
  status: string
}

/** The filters before the person chooses any. */
export const INITIAL_PRAYER_FILTERS: PrayerRequestFilters = Object.freeze({ audience: '', category: '', status: '' })

/** The query of the grid: the table state and the filters. */
export const toPrayerRequestQuery = (state: TableState, filters: PrayerRequestFilters): PrayerRequestQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  audience: toNumberOrUndefined(filters.audience),
  category: toNumberOrUndefined(filters.category),
  status: toNumberOrUndefined(filters.status),
})

/** The query of the prayer chain grid. */
export const toPrayerChainQuery = (state: TableState): PrayerChainQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The first page of the members the picker offers for the text typed so far. */
export const toMemberPickerQuery = (search: string): PrayerMemberQuery => ({ pageNumber: 1, pageSize: 20, search: emptyToUndefined(search) })

/** The options of the member picker. */
export const memberOptions = (members: PrayerMemberOption[]): FieldOption[] => members.map((member) => ({ value: intToText(member.id), label: member.code === '' ? member.fullName : `${member.fullName} (${member.code})` }))

/** A new Add Member form. */
export const emptyPrayerChainMember = (): PrayerChainMemberFormValues => ({ memberId: '' })

/** The JSON body of an add. */
export const toPrayerChainMemberInput = (v: PrayerChainMemberFormValues): PrayerChainMemberInput => ({ memberId: toNumberOrUndefined(v.memberId) ?? 0 })
