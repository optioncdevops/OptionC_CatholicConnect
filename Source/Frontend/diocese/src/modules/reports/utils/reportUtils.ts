import { subMonths } from 'date-fns'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import type { DateRange, Option } from '@app/components/form'
import type { TabItem } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { DirectoryTabKey, PastorTransferReportFilter, PastorTransferReportQuery, ReportParishOption } from '../types/Report.types'

/** The page titles and toast titles of the general reports (the menu titles: Directory is "Parish Details"; the Congregation Report replaced the Institute Report in RC9). */
export const REPORT_TITLES = Object.freeze({ directory: 'Parish Details', congregations: 'Congregation Report', pastorTransfer: 'Pastor Transfer Report' } as const)

/** The routes of the general reports (rule F-22), each also the menu route that carries the feature right. */
export const REPORT_PATHS = Object.freeze({ directory: '/reports/directory', congregations: '/reports/congregations', pastorTransfer: '/reports/pastor-transfer' } as const)

/** The Directory tabs in display order: the key, the tab id and the label. */
export const DIRECTORY_TABS: TabItem<DirectoryTabKey>[] = [
  { key: 'parishes', id: 'tabDirectoryParishes', label: 'Parishes' },
  { key: 'missionParishes', id: 'tabDirectoryMissionParishes', label: 'Mission Parishes' },
  { key: 'associations', id: 'tabDirectoryAssociations', label: 'Associations' },
  { key: 'communities', id: 'tabDirectoryCommunities', label: 'Communities' },
]

/** The first option of the Parish filter: no filter. */
export const ALL_REPORT_PARISHES_LABEL = 'All Parishes'

/** What a posting still in force shows in the Date To column (the API sends `null`). */
export const PRESENT_LABEL = 'Present'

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

/** The main parishes as the options of the Parish filter (the id as text, the label "Name, City" as the API sends it). */
export const toReportParishOptions = (parishes: readonly ReportParishOption[]): Option[] => parishes.map((parish) => ({ value: String(parish.id), label: parish.name }))

/** An active flag as the column shows it. */
export const activeText = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** A yes or no answer as the column shows it. */
export const yesNoText = (value: boolean): string => (value ? 'Yes' : 'No')
