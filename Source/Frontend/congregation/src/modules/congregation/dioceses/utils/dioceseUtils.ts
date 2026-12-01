import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { PresenceQuery } from '../types/Diocese.types'

/** The status of a presence (`dbo.CongregationPresence.Status`). */
export const PRESENCE_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Active' }, { value: '2', label: 'Withdrawn' }] as const)

/** The text of a status code ('' for a code the list does not know). */
export const statusText = (options: readonly { value: string; label: string }[], status: number): string => options.find((option) => option.value === String(status))?.label ?? ''

/** The badge tone of a presence status. */
export const presenceStatusTone = (status: number): 'success' | 'neutral' => (status === 1 ? 'success' : 'neutral')

/** The list query from the table state and the status filter. */
export const toPresenceQuery = (state: TableState, status: string | null): PresenceQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(status),
})
