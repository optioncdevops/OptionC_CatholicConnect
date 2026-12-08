import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { InstitutionReportFilter, InstitutionReportLookup, InstitutionReportQuery } from '../types/InstitutionReport.types'

/** The page title, menu title and toast title of the report (menu "Reports" > "General Reports" > "Institution Report", feature 75). */
export const INSTITUTION_REPORT_TITLE = 'Institution Report'

/** The route of the report (rule F-22), also the menu route that carries the feature right (script 671). */
export const INSTITUTION_REPORT_PATH = '/reports/institutions'

/** The filter row with nothing chosen. */
export const EMPTY_INSTITUTION_REPORT_FILTER: InstitutionReportFilter = Object.freeze({ sponsorKind: '', institutionTypeId: '', locatedInParishId: '', status: '' })

/** The owner kinds of the Owner filter (`dbo.Institution.SponsorKind`). */
export const INSTITUTION_OWNER_OPTIONS: Option[] = [
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
  { value: '3', label: 'Congregation' },
  { value: '4', label: 'Independent Catholic' },
]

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
  sponsorKind: toPositiveInt(filter.sponsorKind),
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

/** The printed filter lines: the label of each chosen filter. */
export const institutionReportPrintLines = (filter: InstitutionReportFilter, types: readonly Option[], parishes: readonly Option[]): string[] => {
  const label = (options: readonly Option[], value: string) => options.find((option) => option.value === value)?.label
  return [
    filter.sponsorKind ? `Owner: ${label(INSTITUTION_OWNER_OPTIONS, filter.sponsorKind) ?? ''}` : undefined,
    filter.institutionTypeId ? `Type: ${label(types, filter.institutionTypeId) ?? ''}` : undefined,
    filter.locatedInParishId ? `Located In: ${label(parishes, filter.locatedInParishId) ?? ''}` : undefined,
    filter.status ? `Status: ${label(INSTITUTION_STATUS_OPTIONS, filter.status) ?? ''}` : undefined,
  ].filter((line): line is string => line !== undefined)
}
