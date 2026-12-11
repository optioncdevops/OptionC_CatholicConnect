import type { Option } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import type { TabItem } from '@app/components/ui'
import { joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CongregationAssignmentEndingQuery,
  CongregationAwayQuery,
  CongregationPlaceQuery,
  CongregationReportBase,
  CongregationReportMember,
  CongregationReportQuery,
  CongregationReportTabKey,
  CongregationSummaryQuery,
} from '../types/CongregationReport.types'
import { toReportQuery } from './reportUtils'

/** The Congregation Report tabs in display order: the key, the tab id and the label. */
export const CONGREGATION_REPORT_TABS: TabItem<CongregationReportTabKey>[] = [
  { key: 'summary', id: 'tabCongregationReportSummary', label: 'Summary' },
  { key: 'away', id: 'tabCongregationReportAway', label: 'Away & Overdue' },
  { key: 'assignmentsEnding', id: 'tabCongregationReportAssignmentsEnding', label: 'Assignments Ending' },
  { key: 'houses', id: 'tabCongregationReportHouses', label: 'Houses' },
  { key: 'works', id: 'tabCongregationReportWorks', label: 'Works' },
]

/** The Type filter (the congregation type of the API: 1 Men, 2 Women); no choice = both. */
export const CONGREGATION_TYPE_OPTIONS: Option[] = [
  { value: '1', label: 'Men' },
  { value: '2', label: 'Women' },
]

/** The Status filter of the Summary tab (the presence status). */
export const PRESENCE_STATUS_OPTIONS: Option[] = [
  { value: '1', label: 'Present' },
  { value: '2', label: 'Withdrawn' },
]

/** The Status filter of the Away & Overdue tab: Away Now lists the away and the overdue (the API's default), Overdue only the overdue. */
export const AWAY_STATUS_OPTIONS: Option[] = [
  { value: '1', label: 'Away Now' },
  { value: '2', label: 'Overdue' },
]

/** The Abroad filter of the Away & Overdue tab. */
export const ABROAD_OPTIONS: Option[] = [
  { value: 'true', label: 'Abroad' },
  { value: 'false', label: 'In The Country' },
]

/** The Status filter of the Assignments Ending tab; no choice = both. */
export const ENDING_STATUS_OPTIONS: Option[] = [
  { value: '1', label: 'Ending Soon' },
  { value: '2', label: 'Overdue' },
]

/** The window of the Assignments Ending tab, in days from today (the API accepts 1 to 365). */
export const ENDING_DAYS_OPTIONS: Option[] = [
  { value: '30', label: '30 Days' },
  { value: '60', label: '60 Days' },
  { value: '90', label: '90 Days' },
  { value: '180', label: '180 Days' },
  { value: '365', label: '365 Days' },
]

/** The window the Assignments Ending tab opens with (the "Ending Soon" window of the congregation pages). */
export const DEFAULT_ENDING_DAYS = '30'

/** The Active filter of the Houses and Works tabs; no choice = both. */
export const ACTIVE_OPTIONS: Option[] = [
  { value: 'true', label: 'Active' },
  { value: 'false', label: 'Inactive' },
]

/** The names of the assignment kinds as the Assignments Ending tab shows them (the kinds of the congregation pages; 3 Parish Institution is retired, IN1). */
const ASSIGNMENT_KIND_NAMES: Readonly<Record<number, string>> = Object.freeze({
  1: 'Residence',
  2: 'Institution',
  4: 'Parish Ministry',
  5: 'Diocesan Institution Or Office',
  6: 'Other / External',
})

/** The applied filters of a tab, as the selects hold them (`''` = no filter). */
export interface CongregationReportFilter {
  type: string
  status: string
  extra: string
}

/** The filters a tab opens with: no type, no status, no extra filter. */
export const EMPTY_REPORT_FILTER: CongregationReportFilter = Object.freeze({ type: '', status: '', extra: '' })

/** The shared part of every tab's query: the page, sort and search of the table and the type. */
const toCongregationReportQuery = (state: TableState, filter: CongregationReportFilter): CongregationReportQuery => ({
  ...toReportQuery(state),
  congregationType: toPositiveInt(filter.type),
})

/** A select value `'true'` / `'false'` as the flag the API takes, or `undefined` for no filter. */
const toFlag = (value: string): boolean | undefined => (value === '' ? undefined : value === 'true')

/** The query of the Summary tab: the shared query and the presence status. */
export const toSummaryQuery = (state: TableState, filter: CongregationReportFilter): CongregationSummaryQuery => ({
  ...toCongregationReportQuery(state, filter),
  status: toPositiveInt(filter.status),
})

/** The query of the Away & Overdue tab: the shared query, the status and the abroad flag (`extra`). */
export const toAwayQuery = (state: TableState, filter: CongregationReportFilter): CongregationAwayQuery => ({
  ...toCongregationReportQuery(state, filter),
  status: toPositiveInt(filter.status),
  isAbroad: toFlag(filter.extra),
})

/** The query of the Assignments Ending tab: the shared query, the status and the window in days (`extra`, 30 when none is chosen). */
export const toAssignmentsEndingQuery = (state: TableState, filter: CongregationReportFilter): CongregationAssignmentEndingQuery => ({
  ...toCongregationReportQuery(state, filter),
  status: toPositiveInt(filter.status),
  days: toPositiveInt(filter.extra) ?? toPositiveInt(DEFAULT_ENDING_DAYS) ?? 0,
})

/** The query of the Houses and Works tabs: the shared query and the active flag (`extra`). */
export const toPlaceQuery = (state: TableState, filter: CongregationReportFilter): CongregationPlaceQuery => ({
  ...toCongregationReportQuery(state, filter),
  isActive: toFlag(filter.extra),
})

/** The congregation as a column shows it: the name and, when there is one, the abbreviation. */
export const congregationText = (row: CongregationReportBase): string => joinFilled([row.congregationName, row.abbreviation], ', ')

/** The congregation type as a column shows it. */
export const congregationTypeText = (type: number): string => (type === 1 ? 'Men' : 'Women')

/** The presence status as a column shows it. */
export const presenceStatusText = (status: number): string => (status === 2 ? 'Withdrawn' : 'Present')

/** The member's name as a column shows it ("Last, First"). */
export const reportMemberName = (row: CongregationReportMember): string => joinFilled([row.lastName, row.firstName], ', ')

/** The status of an absence (2 Away, 3 Overdue) as a column shows it. */
export const awayStatusText = (status: number): string => (status === 3 ? 'Overdue' : 'Away')

/** The status of an ending assignment (2 Ending Soon, 3 Overdue) as a column shows it. */
export const endingStatusText = (status: number): string => (status === 3 ? 'Overdue' : 'Ending Soon')

/** The tone of an absence or assignment status badge: overdue is a warning. */
export const overdueTone = (status: number): 'warning' | 'info' => (status === 3 ? 'warning' : 'info')

/** The assignment kind as a column shows it. */
export const assignmentKindText = (kind: number): string => ASSIGNMENT_KIND_NAMES[kind] ?? '-'

/** A count or a number of days as text ("-" for none). */
export const countText = (value: number | null): string => (value === null ? '-' : String(value))
