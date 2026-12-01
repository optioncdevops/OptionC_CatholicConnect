import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { FamilyImportSummary, FamilyImportView, ImportRowQuery } from '../types/FamilyImport.types'

/** The name the downloaded template is saved under. */
export const FAMILY_TEMPLATE_FILE_NAME = 'Families And Members Import Template.xlsx'

/** The query of the grid of a view: the page, the search, the row order (the API sorts by row number only) and the filter on errors. */
export const toImportRowQuery = (state: TableState, view: FamilyImportView): ImportRowQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0] ? 'rowNo' : undefined,
  sortDescending: state.sorting[0]?.desc,
  hasErrors: view === 'familyErrors' || view === 'memberErrors',
})

/** Whether a view shows the family rows (else the member rows). */
export const isFamilyView = (view: FamilyImportView): boolean => view === 'familyErrors' || view === 'familyValid'

/** The number of families a confirm saves. */
export const familiesToImport = (summary: FamilyImportSummary): number => summary.totalFamilies - summary.familyErrorRows

/** The number of members a confirm saves. */
export const membersToImport = (summary: FamilyImportSummary): number => summary.totalMembers - summary.memberErrorRows

/** The grid to open after an upload: the families with an error, else the members with an error, else the families to import. */
export const firstView = (summary: FamilyImportSummary): FamilyImportView => {
  if (summary.familyErrorRows > 0) return 'familyErrors'
  if (summary.memberErrorRows > 0) return 'memberErrors'
  return 'familyValid'
}
