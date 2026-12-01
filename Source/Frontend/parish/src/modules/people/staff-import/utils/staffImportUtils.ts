import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { ImportRowFilter, ImportRowQuery, StaffImportSummary } from '../types/StaffImport.types'

/** The name the downloaded template is saved under. */
export const STAFF_TEMPLATE_FILE_NAME = 'Staff Import Template.xlsx'

/** The query of a grid of pending rows: the page, the search, the row order (the API sorts by row number only) and the filter on errors. */
export const toImportRowQuery = (state: TableState, filter: ImportRowFilter): ImportRowQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0] ? 'rowNo' : undefined,
  sortDescending: state.sorting[0]?.desc,
  hasErrors: filter === 'errors',
})

/** The number of pending rows a confirm saves. */
export const rowsToImport = (summary: StaffImportSummary): number => summary.totalRows - summary.errorRows

/** The grid to open after an upload: the rows with an error when there are any, else the rows to import. */
export const firstFilter = (summary: StaffImportSummary): ImportRowFilter => (summary.errorRows > 0 ? 'errors' : 'valid')
