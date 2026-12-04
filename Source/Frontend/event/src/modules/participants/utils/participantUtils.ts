import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { ParticipantQuery } from '../types/Participant.types'

/** The query of the list from the table state. */
export const toParticipantQuery = (state: TableState): ParticipantQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})
