import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { ArchivedMemberQuery, ArchivedStaffQuery } from '../types/ArchivedMember.types'

/** The query of a grid (members or staff) from the table state: the page, the sort and the search. */
export const toArchivedMemberQuery = (state: TableState): ArchivedMemberQuery | ArchivedStaffQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})
