import { subMonths } from 'date-fns'
import type { ColumnDef } from '@tanstack/react-table'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import type { DateRange, Option } from '@app/components/formControls'
import type { PrintableTableColumn, TabItem } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  DirectoryTabKey,
  InstituteMemberQuery,
  InstituteReportRow,
  InstituteTabKey,
  PastorTransferReportFilter,
  PastorTransferReportQuery,
  ReportParishOption,
} from '../types/Report.types'

/** The page titles and toast titles of the general reports (the menu titles: Directory is "Parish Details"). */
export const REPORT_TITLES = Object.freeze({ directory: 'Parish Details', institutes: 'Institute Report', pastorTransfer: 'Pastor Transfer Report' } as const)

/** The routes of the general reports (rule F-22), each also the menu route that carries the feature right. */
export const REPORT_PATHS = Object.freeze({ directory: '/reports/directory', institutes: '/reports/institutes', pastorTransfer: '/reports/pastor-transfer' } as const)

/** The Directory tabs in display order: the key, the tab id and the label. */
export const DIRECTORY_TABS: TabItem<DirectoryTabKey>[] = [
  { key: 'parishes', id: 'tabDirectoryParishes', label: 'Parishes' },
  { key: 'missionParishes', id: 'tabDirectoryMissionParishes', label: 'Mission Parishes' },
  { key: 'associations', id: 'tabDirectoryAssociations', label: 'Associations' },
  { key: 'communities', id: 'tabDirectoryCommunities', label: 'Communities' },
]

/** The Institute Report tabs in display order: the key, the tab id and the label. */
export const INSTITUTE_TABS: TabItem<InstituteTabKey>[] = [
  { key: 'institutes', id: 'tabInstitutes', label: 'Institutes' },
  { key: 'members', id: 'tabInstituteMembers', label: 'Members' },
  { key: 'institutions', id: 'tabInstitutions', label: 'Institutions' },
]

/** The first option of the Institute filter and of the Parish filter: no filter. */
export const ALL_INSTITUTES_LABEL = 'All Institutes'
export const ALL_REPORT_PARISHES_LABEL = 'All Parishes'

/** What a posting still in force shows in the Date To column (the API sends `null`). */
export const PRESENT_LABEL = 'Present'

/** The institutes the Members filter offers: the first page at the largest page size, by name (the institutes of a diocese are few). */
export const INSTITUTE_OPTIONS_QUERY: PageQuery = Object.freeze({ pageNumber: 1, pageSize: 100, sortBy: 'name' })

/** The table state of the Pastor Transfer report: newest first, as the API orders it by default, so the column header shows it. */
export const INITIAL_TRANSFER_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'dateFrom', desc: true }] }

/** The list query of a report tab from the table state: the page, the size, the search and the sort. */
export const toReportQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the Members tab: the list query and the chosen institute (`''` = every institute). */
export const toInstituteMemberQuery = (state: TableState, instituteFilter: string): InstituteMemberQuery => ({
  ...toReportQuery(state),
  instituteId: toPositiveInt(instituteFilter),
})

/** The default filter of the Pastor Transfer report: every parish and the last 12 months ending today. */
export const defaultTransferFilter = (): PastorTransferReportFilter => ({ parishId: '', from: todayIsoDate(subMonths(new Date(), 12)), to: todayIsoDate() })

/** The date range of the filter as the range field holds it. */
export const toTransferRange = (filter: PastorTransferReportFilter): DateRange => ({ from: filter.from, to: filter.to })

/** The query of the Pastor Transfer report: the list query, the parish and the date range (both dates are always sent, so the page shows the range it asked for). */
export const toPastorTransferReportQuery = (state: TableState, filter: PastorTransferReportFilter): PastorTransferReportQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  parishId: toPositiveInt(filter.parishId),
  fromDate: emptyToUndefined(filter.from),
  toDate: emptyToUndefined(filter.to),
})

/** The institutes as the options of the Institute filter (the id as text, the institute name). */
export const toInstituteOptions = (institutes: readonly InstituteReportRow[]): Option[] => institutes.map((institute) => ({ value: String(institute.id), label: institute.name }))

/** The main parishes as the options of the Parish filter (the id as text, the label "Name, City" as the API sends it). */
export const toReportParishOptions = (parishes: readonly ReportParishOption[]): Option[] => parishes.map((parish) => ({ value: String(parish.id), label: parish.name }))

/** The status of an institute as the column shows it. */
export const activeText = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** A yes or no answer as the column shows it. */
export const yesNoText = (value: boolean): string => (value ? 'Yes' : 'No')

/** The text of a column's cell for one row: its accessor's value as text (`-` for none), read the way the on-screen table reads it. */
const cellValue = <T,>(column: ColumnDef<T>, row: T, index: number): string => {
  let value: unknown
  if ('accessorFn' in column) value = column.accessorFn(row, index)
  else if ('accessorKey' in column && typeof row === 'object' && row !== null) value = (row as Record<string, unknown>)[String(column.accessorKey)]
  return typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean' ? String(value) : ''
}

/** The columns of an on-screen report table as the columns of its printed sheet: the same headers and cell text, a right-aligned column stays right-aligned. */
export const toPrintColumns = <T,>(columns: readonly ColumnDef<T>[]): PrintableTableColumn<T>[] =>
  columns.map((column, position) => ({
    key: column.id ?? String(position),
    header: typeof column.header === 'string' ? column.header : '',
    cell: (row: T) => cellValue(column, row, position),
    align: column.meta?.align === 'right' ? 'end' : 'start',
  }))

/** The line that says what the search of a printed report was (`Search: Mary`); `undefined` when there is no search. */
export const searchLine = (search: string): string | undefined => (emptyToUndefined(search) === undefined ? undefined : `Search: ${search.trim()}`)

/** The filter lines of the printed Pastor Transfer report: the applied parish (every parish when none) and the applied date range. */
export const transferPrintLines = (filter: PastorTransferReportFilter, parishes: readonly Option[]): string[] => [
  `Parish: ${parishes.find((option) => option.value === filter.parishId)?.label ?? ALL_REPORT_PARISHES_LABEL}`,
  `Period: ${formatDate(filter.from)} - ${formatDate(filter.to)}`,
]

/** The filter line of the printed Members tab: the chosen institute (every institute when none). */
export const instituteLine = (instituteId: string, institutes: readonly Option[]): string =>
  `Institute: ${institutes.find((option) => option.value === instituteId)?.label ?? ALL_INSTITUTES_LABEL}`
