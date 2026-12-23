import { formatDate } from '@app/utilities/dateFormat'
import type { HistoryTimelineEntry } from '../pages/partials/HistoryTimelineView'
import { isoYear, todayIsoDate } from '@app/utilities/dateFormat'
import type { Datum } from '@app/components/charts'
import type {
  CongregationHistoryRow, HealthCompareMode, InstitutionHistoryRow, HealthGrowthPoint, HealthKpi, HealthNameCount, HealthPeriod, LeadershipAppointment, LeadershipStatus, PastorHistoryRow,
} from '../types/HealthDashboard.types'

export const HEALTH_DASHBOARD_TITLE = 'Diocese Health Dashboard'

/** The six sections of the dashboard, in tab order; Diocese Overview is the landing tab. */
export type HealthTabKey = 'overview' | 'leadership' | 'parishes' | 'congregations' | 'ministries' | 'institutions' | 'governance'

export const HEALTH_TAB_KEYS: readonly HealthTabKey[] = ['overview', 'leadership', 'parishes', 'congregations', 'ministries', 'institutions', 'governance']

export const HEALTH_TAB_LABELS: Record<HealthTabKey, string> = {
  overview: 'Diocese Overview',
  leadership: 'Leadership & Historical Records',
  parishes: 'Parish Analytics',
  congregations: 'Congregations & Clergy',
  ministries: 'Ministries & Activities',
  institutions: 'Institutions & Schools',
  governance: 'Governance & Reports',
}

/** True when the text is one of the tab keys (an alert points at a tab by key). */
export const isHealthTabKey = (value: string): value is HealthTabKey => HEALTH_TAB_KEYS.some((key) => key === value)

export const COMPARE_OPTIONS = [
  { value: '0', label: 'No Comparison' },
  { value: '1', label: 'Previous Period' },
  { value: '2', label: 'Year Over Year' },
] as const

export const toCompareMode = (value: string | null): HealthCompareMode => (value === '1' ? 1 : value === '2' ? 2 : 0)

/** The default period: 1 January of this year to today, no comparison. */
export function defaultHealthPeriod(): HealthPeriod {
  const today = todayIsoDate()
  const year = isoYear(today)
  return { fromDate: year === undefined ? today : `${String(year)}-01-01`, toDate: today, compareMode: 0 }
}

/** What the comparison column of a KPI card says: the change against the comparison period, or the reason there is none. */
export function kpiTrend(kpi: HealthKpi, compareMode: HealthCompareMode): { text: string; tone: 'success' | 'danger' | 'neutral' } | undefined {
  if (compareMode === 0 || !kpi.available || kpi.current === null || kpi.previous === null) return undefined
  const change = kpi.current - kpi.previous
  if (change === 0) return { text: `No change (was ${String(kpi.previous)})`, tone: 'neutral' }
  return { text: `${change > 0 ? '+' : ''}${String(change)} (was ${String(kpi.previous)})`, tone: change > 0 ? 'success' : 'danger' }
}

export const toDatums = (rows: readonly HealthNameCount[]): Datum[] => rows.map((row) => ({ name: row.name, value: row.count }))

export type GrowthSeries = 'parishes' | 'ministries' | 'institutions' | 'religiousInstitutes' | 'clergy'

export const GROWTH_SERIES: readonly { key: GrowthSeries; label: string }[] = [
  { key: 'parishes', label: 'Parishes' },
  { key: 'clergy', label: 'Clergy' },
  { key: 'religiousInstitutes', label: 'Institutes' },
  { key: 'ministries', label: 'Ministries' },
  { key: 'institutions', label: 'Institutions' },
]

/** One growth series as chart points; null years are left out so no figure is invented, and `hasSource` says whether any year has data. */
export function growthSeries(points: readonly HealthGrowthPoint[], series: GrowthSeries): { data: Datum[]; hasSource: boolean } {
  const data: Datum[] = []
  for (const point of points) {
    const value = point[series]
    if (value !== null) data.push({ name: String(point.year), value })
  }
  return { data, hasSource: data.length > 0 }
}

export const LEADERSHIP_STATUS_TONE: Record<LeadershipStatus, 'success' | 'neutral' | 'info'> = { Current: 'success', Former: 'neutral', Upcoming: 'info' }

/** A camelCase field name of a profile answer as a Title Case label ("establishedOn" -> "Established On"). */
export const titleFromKey = (key: string): string =>
  key.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/^./, (first) => first.toUpperCase())

//#region History timeline
const periodLabel = (from: string, to: string | null) => `${formatDate(from)} - ${to ? formatDate(to) : 'Ongoing'}`

/** One appointment as a timeline entry: the period and the status on the left, the person with the vision, mission, priorities and outcomes on the right. */
export const toAppointmentEntry = (row: LeadershipAppointment): HistoryTimelineEntry => ({
  key: String(row.id),
  id: `btnTimelineAppointment${String(row.id)}`,
  dateLabel: periodLabel(row.startsOn, row.endsOn),
  title: row.designation,
  subtitle: row.personName ?? 'Person Not Shown',
  status: { label: row.status, tone: LEADERSHIP_STATUS_TONE[row.status] },
  personName: row.personName,
  photoUrl: row.photoUrl ?? undefined,
  heading: row.designation,
  facts: [
    { label: 'Appointed On', value: formatDate(row.appointedOn) },
    { label: 'Appointment Authority', value: row.appointmentAuthority },
    { label: 'Effective From', value: formatDate(row.startsOn) },
    { label: 'Effective To', value: row.endsOn ? formatDate(row.endsOn) : 'Ongoing' },
    { label: 'Decree', value: row.decreeNote },
    { label: 'Previous Designation', value: row.previousDesignation },
  ],
  notes: [
    { label: 'Vision', value: row.vision },
    { label: 'Mission', value: row.mission },
    { label: 'Pastoral Priorities', value: row.priorities },
    { label: 'Outcomes And Achievements', value: row.achievements },
  ],
})

/** One pastor or administrator assignment as a timeline entry. */
export const toPastorEntry = (row: PastorHistoryRow, index: number): HistoryTimelineEntry => ({
  key: `${String(row.parishId)}-${row.dateFrom}-${row.role}-${String(index)}`,
  id: `btnTimelinePastor${String(row.parishId)}${row.dateFrom.replaceAll('-', '')}`,
  dateLabel: periodLabel(row.dateFrom, row.dateTo),
  title: row.parishName,
  subtitle: row.personName ?? 'Person Not Shown',
  status: { label: row.dateTo ? 'Former' : 'Current', tone: row.dateTo ? 'neutral' : 'success' },
  personName: row.personName,
  photoUrl: row.photoUrl ?? undefined,
  heading: row.parishName,
  facts: [
    { label: 'Position', value: row.role },
    { label: 'From', value: formatDate(row.dateFrom) },
    { label: 'To', value: row.dateTo ? formatDate(row.dateTo) : 'Ongoing' },
  ],
})
//#endregion

/** One step of a congregation's history as a timeline entry: a leadership term or a community in a parish. */
export const toCongregationEntry = (row: CongregationHistoryRow): HistoryTimelineEntry => ({
  key: String(row.id),
  id: `btnTimelineCongregation${String(row.id)}`,
  dateLabel: periodLabel(row.dateFrom, row.dateTo),
  title: row.place ? `${row.title}: ${row.place}` : row.title,
  subtitle: row.personName ?? 'Person Not Shown',
  status: { label: row.dateTo ? 'Former' : 'Current', tone: row.dateTo ? 'neutral' : 'success' },
  personName: row.personName,
  photoUrl: row.photoUrl ?? undefined,
  heading: row.title,
  facts: [
    { label: 'Place', value: row.place ?? 'Province' },
    { label: 'From', value: formatDate(row.dateFrom) },
    { label: 'To', value: row.dateTo ? formatDate(row.dateTo) : 'Ongoing' },
    { label: 'Note', value: row.note },
  ],
})

/** One step of an institution's history as a timeline entry: its opening, a leadership term or a building project. */
export const toInstitutionEntry = (row: InstitutionHistoryRow): HistoryTimelineEntry => ({
  key: String(row.id),
  id: `btnTimelineInstitution${String(row.id)}`,
  dateLabel: periodLabel(row.dateFrom, row.dateTo),
  title: row.title,
  subtitle: row.personName ?? 'Person Not Shown',
  status: { label: row.dateTo ? 'Former' : 'Current', tone: row.dateTo ? 'neutral' : 'success' },
  personName: row.personName,
  photoUrl: row.photoUrl ?? undefined,
  heading: row.title,
  facts: [
    { label: 'From', value: formatDate(row.dateFrom) },
    { label: 'To', value: row.dateTo ? formatDate(row.dateTo) : 'Ongoing' },
    { label: 'Note', value: row.note },
  ],
})

const NAME_TITLES = /^(?:(?:most|right|very|reverend|rev|msgr|monsignor|fr|father|dr|mr|mrs|ms|sr|sister|br|brother|deacon|bishop|archbishop|cardinal)\.?\s+)+/i

/** The name an avatar draws its letters from: the titles and middle names are left out so the initials are those of the first and last name ("Most Rev. Thomas A. Whitfield" gives "TW"). */
export function avatarName(name: string): string {
  const words = name.replace(NAME_TITLES, '').split(/\s+/).filter(Boolean)
  const first = words[0]
  const last = words[words.length - 1]
  return first === undefined || last === undefined ? name : `${first} ${last}`
}
