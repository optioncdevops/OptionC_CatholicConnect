import type { FieldOption } from '@app/components/formControls'
import type { PrintableTableColumn } from '@app/components/ui'
import { formatClockTime, formatDate, formatUtcDateTime, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ClusterDashboard,
  ClusterDashboardApproval,
  ClusterDashboardEvent,
  ClusterDashboardFigures,
  ClusterDashboardFilterValues,
  ClusterDashboardParish,
  ClusterDashboardQuery,
  ClusterDashboardTab,
  ClusterFigureDefinition,
  ClusterFigureKey,
  ClusterMetric,
  ClusterReportKey,
  ClusterSwitchFormValues,
} from '../types/ClusterDashboard.types'

/** The route of the page (`RoutePath` of feature 129, script 856). */
export const CLUSTER_DASHBOARD_PATHS = Object.freeze({ dashboard: '/cluster-dashboard', home: '/' } as const)

/** The register counts (now). */
export const REGISTER_FIGURES: readonly ClusterFigureDefinition[] = Object.freeze([
  { key: 'families', label: 'Families' },
  { key: 'members', label: 'Members' },
  { key: 'councils', label: 'Councils' },
  { key: 'associations', label: 'Associations' },
  { key: 'communities', label: 'Communities' },
  { key: 'institutions', label: 'Institutions' },
])

/** The parish groups: the registers other than families and members. */
const PARISH_GROUP_FIGURES: readonly ClusterFigureDefinition[] = Object.freeze(REGISTER_FIGURES.slice(2))

/** The sacraments recorded in the period. */
export const SACRAMENT_FIGURES: readonly ClusterFigureDefinition[] = Object.freeze([
  { key: 'baptisms', label: 'Baptisms' },
  { key: 'firstCommunions', label: 'First Holy Communions' },
  { key: 'confirmations', label: 'Confirmations' },
  { key: 'marriages', label: 'Marriages' },
  { key: 'funerals', label: 'Funerals' },
  { key: 'anointings', label: 'Anointing Of The Sick' },
])

/** The requests: made in the period, and open now. */
export const REQUEST_FIGURES: readonly ClusterFigureDefinition[] = Object.freeze([
  { key: 'sacramentRequests', label: 'Sacrament Requests' },
  { key: 'pendingSacramentRequests', label: 'Pending Sacrament Requests' },
  { key: 'pendingMassRequests', label: 'Pending Mass Requests' },
])

/** Every figure, in report order. */
export const ALL_FIGURES: readonly ClusterFigureDefinition[] = Object.freeze([...REGISTER_FIGURES, ...SACRAMENT_FIGURES, ...REQUEST_FIGURES])

/** The tabs of the page. */
export const CLUSTER_DASHBOARD_TABS = Object.freeze([
  { key: 'dashboard', id: 'tabClusterDashboard', label: 'Dashboard' },
  { key: 'reports', id: 'tabClusterReports', label: 'Consolidated Reports' },
] as const satisfies readonly { key: ClusterDashboardTab; id: string; label: string }[])

/** The consolidated reports. */
export const CLUSTER_REPORTS = Object.freeze([
  { key: 'statistical', id: 'tabReportStatistical', label: 'Cluster Statistical Report', description: 'The registers, the sacraments and the requests of the whole selection.' },
  { key: 'comparative', id: 'tabReportComparative', label: 'Parish-Wise Comparative Report', description: 'Every figure side by side for each parish of the selection.' },
  { key: 'sacramental', id: 'tabReportSacramental', label: 'Sacramental Statistical Report', description: 'The sacraments recorded in the period, parish by parish.' },
  { key: 'requests', id: 'tabReportRequests', label: 'Sacrament Request Report', description: 'The sacrament requests of the period and the requests still open, parish by parish.' },
  { key: 'approvals', id: 'tabReportApprovals', label: 'Pending Approvals Report', description: 'Every sacrament and mass request waiting for a decision.' },
] as const satisfies readonly { key: ClusterReportKey; id: string; label: string; description: string }[])

/** The title of each report. */
export const clusterReportTitle = (key: ClusterReportKey): string => CLUSTER_REPORTS.find((report) => report.key === key)?.label ?? ''

/** The line that says what a report holds. */
export const clusterReportDescription = (key: ClusterReportKey): string => CLUSTER_REPORTS.find((report) => report.key === key)?.description ?? ''

/** The kinds of an open approval (`ClusterDashboardApprovalResult.Kind`). */
const APPROVAL_KIND_LABELS: Readonly<Record<number, string>> = Object.freeze({ 1: 'Sacrament Request', 2: 'Mass Request' })

/** The label of an approval kind. */
export const approvalKindLabel = (kind: number): string => APPROVAL_KIND_LABELS[kind] ?? ''

/** The first filter: every parish, the last twelve months (as the other reports). */
export const defaultClusterFilters = (): ClusterDashboardFilterValues => ({ parishId: '', fromDate: shiftIsoDate(todayIsoDate(), -12), toDate: todayIsoDate() })

/** The query of the filter: an empty parish is not sent (every parish of the cluster). */
export const toClusterQuery = (values: ClusterDashboardFilterValues): ClusterDashboardQuery => {
  const filterParishId = toPositiveInt(values.parishId)
  return filterParishId === undefined ? { dateFrom: values.fromDate, dateTo: values.toDate } : { filterParishId, dateFrom: values.fromDate, dateTo: values.toDate }
}

/** The parish of the switch form, or undefined when none is chosen. */
export const switchParishId = (values: ClusterSwitchFormValues): number | undefined => toPositiveInt(values.parishId)

/** The name of a parish with "(Main Parish)" for the main one. */
export const parishLabel = (parish: ClusterDashboardParish): string => (parish.isMainParish ? `${parish.parishName} (Main Parish)` : parish.parishName)

/** The parish filter: every parish of the cluster. */
export const toParishFilterOptions = (parishes: readonly ClusterDashboardParish[]): FieldOption[] =>
  parishes.map((parish) => ({ value: intToText(parish.parishId), label: parishLabel(parish) }))

/** The parish switch: every parish of the cluster; the one the user works in now cannot be chosen again. */
export const toSwitchOptions = (parishes: readonly ClusterDashboardParish[]): FieldOption[] =>
  parishes.map((parish) => ({ value: intToText(parish.parishId), label: parish.isHome ? `${parishLabel(parish)} - My Parish` : parishLabel(parish), disabled: parish.isCurrent }))

/** The parish the user works in now. */
export const currentParish = (parishes: readonly ClusterDashboardParish[]): ClusterDashboardParish | undefined => parishes.find((parish) => parish.isCurrent)

/** The line under the page title: the parish the user works in now. */
export const workingInLine = (parishes: readonly ClusterDashboardParish[]): string | undefined => {
  const current = currentParish(parishes)
  return current ? `Working In: ${parishLabel(current)}` : undefined
}

/** The open approvals of a set of figures (sacrament and mass requests waiting for a decision). */
export const pendingApprovals = (figures: ClusterDashboardFigures): number => figures.pendingSacramentRequests + figures.pendingMassRequests

/** The tiles of a group of figures. */
export const figureMetrics = (figures: ClusterDashboardFigures, definitions: readonly ClusterFigureDefinition[]): ClusterMetric[] =>
  definitions.map((definition) => ({ id: definition.key, label: definition.label, value: figures[definition.key] }))

/** The sum of a group of figures. */
const sumOf = (figures: ClusterDashboardFigures, definitions: readonly ClusterFigureDefinition[]): number => definitions.reduce((sum, definition) => sum + figures[definition.key], 0)

/** The highlights over a report: the counts that report is about, as tiles (three or six, so the rows are full). */
export const reportHighlights = (key: ClusterReportKey, dashboard: ClusterDashboard): ClusterMetric[] => {
  const { totals } = dashboard
  if (key === 'sacramental') return figureMetrics(totals, SACRAMENT_FIGURES)
  if (key === 'requests') return figureMetrics(totals, REQUEST_FIGURES)
  if (key === 'approvals') {
    return [
      { id: 'pendingApprovals', label: 'Pending Approvals', value: pendingApprovals(totals) },
      { id: 'pendingSacramentRequests', label: 'Sacrament Requests', value: totals.pendingSacramentRequests },
      { id: 'pendingMassRequests', label: 'Mass Requests', value: totals.pendingMassRequests },
    ]
  }
  return [
    { id: 'parishes', label: 'Parishes', value: dashboard.figures.length },
    { id: 'families', label: 'Families', value: totals.families },
    { id: 'members', label: 'Members', value: totals.members },
    { id: 'groups', label: 'Parish Groups', value: sumOf(totals, PARISH_GROUP_FIGURES) },
    { id: 'sacraments', label: 'Sacraments', value: sumOf(totals, SACRAMENT_FIGURES) },
    { id: 'pendingApprovals', label: 'Pending Approvals', value: pendingApprovals(totals) },
  ]
}

/** The date and start time of an event. */
export const eventWhen = (event: ClusterDashboardEvent): string => (event.isAllDay || !event.timeFrom ? formatDate(event.startDate) : `${formatDate(event.startDate)} ${formatClockTime(event.timeFrom)}`)

/** The period line of a report. */
export const periodLine = (values: ClusterDashboardFilterValues): string => `Period: ${formatDate(values.fromDate)} To ${formatDate(values.toDate)}`

/** The parish line of a report. */
export const parishScopeLine = (values: ClusterDashboardFilterValues, parishes: readonly ClusterDashboardParish[]): string => {
  const parish = parishes.find((item) => intToText(item.parishId) === values.parishId)
  return `Parish: ${parish ? parish.parishName : 'All Parishes Of The Cluster'}`
}

/** The letterhead of a report: the cluster and its main parish. */
export const clusterLetterhead = (dashboard: ClusterDashboard): string[] =>
  dashboard.cluster ? [`${dashboard.cluster.name} (${dashboard.cluster.code})`, `Main Parish: ${dashboard.cluster.mainParishName}`] : []

/** The line under a printed report. */
export const printedLine = (): string => `Printed On ${formatDate(todayIsoDate())}`

/** The figures of a report. */
export const reportFigures = (key: ClusterReportKey): readonly ClusterFigureDefinition[] => {
  if (key === 'sacramental') return SACRAMENT_FIGURES
  if (key === 'requests') return REQUEST_FIGURES
  return ALL_FIGURES
}

/** The value of one figure as text. */
export const figureText = (figures: ClusterDashboardFigures, key: ClusterFigureKey): string => intToText(figures[key])

/** The columns of the statistical report: the particular and the cluster total. */
export const statisticalColumns = (totals: ClusterDashboardFigures): PrintableTableColumn<ClusterFigureDefinition>[] => [
  { key: 'particular', header: 'Particulars', cell: (row) => row.label },
  { key: 'total', header: 'Total', cell: (row) => figureText(totals, row.key), align: 'end' },
]

/** The columns of a comparative report: the particular, one column per selected parish and the total. */
export const comparativeColumns = (dashboard: ClusterDashboard): PrintableTableColumn<ClusterFigureDefinition>[] => [
  { key: 'particular', header: 'Particulars', cell: (row) => row.label },
  ...dashboard.figures.map((parish): PrintableTableColumn<ClusterFigureDefinition> => ({ key: `parish${intToText(parish.parishId)}`, header: parish.parishName, cell: (row) => figureText(parish, row.key), align: 'end' })),
  { key: 'total', header: 'Total', cell: (row) => figureText(dashboard.totals, row.key), align: 'end' },
]

/** The columns of the pending approvals report. */
export const APPROVAL_REPORT_COLUMNS: readonly PrintableTableColumn<ClusterDashboardApproval>[] = Object.freeze([
  { key: 'kind', header: 'Request', cell: (row) => approvalKindLabel(row.kind) },
  { key: 'title', header: 'Details', cell: (row) => row.title },
  { key: 'parish', header: 'Parish', cell: (row) => row.parishName },
  { key: 'requestedBy', header: 'Requested By', cell: (row) => row.requestedByName },
  { key: 'requestedAt', header: 'Requested On', cell: (row) => formatUtcDateTime(row.requestedAt) },
])

/** The key of an approval row (two kinds may share an id). */
export const approvalRowId = (row: ClusterDashboardApproval): string => `${intToText(row.kind)}-${intToText(row.id)}`
