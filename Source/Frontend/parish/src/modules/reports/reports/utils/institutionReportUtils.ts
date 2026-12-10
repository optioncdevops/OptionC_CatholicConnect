import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { InstitutionReportFilter, InstitutionReportLookup, InstitutionReportQuery, InstitutionReportRow } from '../types/InstitutionReport.types'

/** The page title, menu title and toast title of the report (menu "Reports" > "General Reports" > "Institution Report", feature 128). */
export const INSTITUTION_REPORT_TITLE = 'Institution Report'

/** The route of the report (rule F-22), also the menu route that carries the feature right (script 672). */
export const INSTITUTION_REPORT_PATH = '/institution-report'

/** The filter row with nothing chosen. */
export const EMPTY_INSTITUTION_REPORT_FILTER: InstitutionReportFilter = Object.freeze({ sponsorKind: '', institutionTypeId: '', locatedInParishId: '', status: '', parishRelation: '' })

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

/** The values of the Relation filter (to the parish; the server also counts its mission parishes): 1 owned, 2 located in, 3 supported. */
export const INSTITUTION_RELATION_OPTIONS: Option[] = [
  { value: '1', label: 'Owned' },
  { value: '2', label: 'Located In' },
  { value: '3', label: 'Supported' },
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
  parishRelation: toPositiveInt(filter.parishRelation),
})

/** The relations of a row to the signed-in parish as the column shows them ("Owned, Located In"). */
export const institutionRelationText = (row: Pick<InstitutionReportRow, 'isOwned' | 'isLocatedIn' | 'isSupported'>): string =>
  [row.isOwned ? 'Owned' : undefined, row.isLocatedIn ? 'Located In' : undefined, row.isSupported ? 'Supported' : undefined].filter((part) => part !== undefined).join(', ')

/** A filter list of the API as select options (the id as text). */
export const toInstitutionReportOptions = (items: readonly InstitutionReportLookup[]): Option[] => items.map((item) => ({ value: String(item.id), label: item.name }))

/** The parishes of the Located In Parish filter: the mission parishes (those with a main parish in `detail`) are left out (owner decision: no mission parish in the Parish app). */
export const toInstitutionReportParishOptions = (items: readonly InstitutionReportLookup[]): Option[] => toInstitutionReportOptions(items.filter((item) => !item.detail))

/** The status of a row as the column shows it. */
export const institutionStatusText = (isActive: boolean): string => (isActive ? 'Active' : 'Closed')

/** The head of a row as the column shows it: "Name (Job Role)", or `-`. */
export const institutionHeadText = (headName: string | null, headJobRole: string | null): string =>
  headName ? (headJobRole ? `${headName} (${headJobRole})` : headName) : '-'
