import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { InstitutionReportFilter, InstitutionReportLookup, InstitutionReportQuery } from '../types/InstitutionReport.types'

/** The page title, menu title and toast title of the report (reached from the Institutions list, feature 8, Provincial only). */
export const INSTITUTION_REPORT_TITLE = 'Institution Report'

/** The route of the report (rule F-22); the right is the Institutions menu entry's (`/institutions`, feature 8). */
export const INSTITUTION_REPORT_PATH = '/institution-report'

/** The filter row with nothing chosen. */
export const EMPTY_INSTITUTION_REPORT_FILTER: InstitutionReportFilter = Object.freeze({ institutionTypeId: '', locatedInParishId: '', status: '' })

/** The values of the Status filter. */
export const INSTITUTION_STATUS_OPTIONS: Option[] = [
  { value: 'active', label: 'Active' },
  { value: 'closed', label: 'Closed' },
]

/** The Status filter as the API takes it: active true, closed false, all undefined. */
const STATUS_TO_ACTIVE: Readonly<Record<string, boolean>> = { active: true, closed: false }

/** The query of the report from the table state and the filter row. */
export const toInstitutionReportQuery = (state: TableState, filter: InstitutionReportFilter): InstitutionReportQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  institutionTypeId: toPositiveInt(filter.institutionTypeId),
  locatedInParishId: toPositiveInt(filter.locatedInParishId),
  isActive: STATUS_TO_ACTIVE[filter.status],
})

/** A filter list of the API as select options (the id as text; a mission parish shows its main parish). */
export const toInstitutionReportOptions = (items: readonly InstitutionReportLookup[]): Option[] =>
  items.map((item) => ({ value: String(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name }))

/** The status of a row as the column shows it. */
export const institutionStatusText = (isActive: boolean): string => (isActive ? 'Active' : 'Closed')

/** The head of a row as the column shows it: "Name (Job Role)", or `-`. */
export const institutionHeadText = (headName: string | null, headJobRole: string | null): string =>
  headName ? (headJobRole ? `${headName} (${headJobRole})` : headName) : '-'
