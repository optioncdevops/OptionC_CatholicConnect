import { richTextToPlain } from '@app/utilities/richText'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import { formatDate, isoDatePart, isoYear, monthName } from '@app/utilities/dateFormat'
import type { DashboardAnnouncement, DashboardBirthday, DashboardBreakdown, DashboardClergySegment, DashboardCounts, DashboardDateRow, DashboardInstitutionFigure, DashboardInstitutions, DashboardJubilee, DashboardMetric, DashboardSchools, DashboardSetupStep, DashboardStat, LegacyDashboardSchools } from '../types/Dashboard.types'

const COUNT_FORMAT = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

/** A count of records as whole-number text with thousands separators (18,420); the shared formatAmount is a two-decimal money format and is not used for counts. */
export const formatCount = (value: number): string => COUNT_FORMAT.format(value)

/** The page title of the dashboard (and the title of its failed-load alert). */
export const DASHBOARD_TITLE = 'Dashboard'

/** What a count card shows when the figure is unknown (the Parish portal tables are not there). */
const NO_FIGURE = '-'

/** The cards of the count grid in display order: the key of the count and the card label. */
const STAT_LABELS: readonly { key: keyof DashboardCounts; label: string }[] = [
  { key: 'parishes', label: 'Parishes' },
  { key: 'clusters', label: 'Clusters' },
  { key: 'vicariates', label: 'Deaneries' },
  { key: 'pastors', label: 'Pastors' },
  { key: 'staff', label: 'Staff' },
  { key: 'religiousMen', label: 'Religious Men' },
  { key: 'religiousWomen', label: 'Religious Women' },
  { key: 'seminarians', label: 'Seminarians' },
  { key: 'institutes', label: 'Institutes' },
  { key: 'congregations', label: 'Congregations' },
  { key: 'religiousAwayNow', label: 'Religious Away Now' },
  { key: 'ministryBodies', label: 'Ministry Bodies' },
  { key: 'programs', label: 'Programs' },
  { key: 'families', label: 'Families' },
  { key: 'members', label: 'Members' },
]

/** The module a count card opens, for the counts the app has a page for. */
const STAT_ROUTES: Partial<Record<keyof DashboardCounts, string>> = {
  parishes: '/parishes',
  clusters: '/clusters',
  vicariates: '/vicariates',
  institutes: '/institutes',
  pastors: '/priests',
}

/** The counts of the clergy and religious life. */
const CLERGY_KEYS: readonly (keyof DashboardCounts)[] = ['pastors', 'religiousMen', 'religiousWomen', 'seminarians']

/** The counts of the community and its operations. */
const COMMUNITY_KEYS: readonly (keyof DashboardCounts)[] = ['staff', 'members', 'families', 'ministryBodies', 'programs']

/** The counts of the religious congregations (RC9). */
const CONGREGATION_KEYS: readonly (keyof DashboardCounts)[] = ['congregations', 'religiousAwayNow']

/** The count cards of the dashboard: every count as text, '-' for a count the API could not give (`null`). */
export const toDashboardStats = (counts: DashboardCounts): DashboardStat[] =>
  STAT_LABELS.map(({ key, label }) => ({ key, label, value: counts[key] === null ? NO_FIGURE : String(counts[key]), to: STAT_ROUTES[key] }))

/** The four headline counts shown as large tiles above the rest. */
const HEADLINE_KEYS: readonly (keyof DashboardCounts)[] = ['parishes', 'pastors', 'vicariates', 'institutes']

/** The headline tiles of the dashboard, in display order. */
export const toHeadlineStats = (counts: DashboardCounts): DashboardStat[] =>
  toDashboardStats(counts).filter((stat) => HEADLINE_KEYS.includes(stat.key)).sort((a, b) => HEADLINE_KEYS.indexOf(a.key) - HEADLINE_KEYS.indexOf(b.key))

/** The community and operations counts, in display order (the people counts are in the clergy breakdown). */
export const toCommunityStats = (counts: DashboardCounts): DashboardStat[] => {
  const stats = toDashboardStats(counts)
  return COMMUNITY_KEYS.flatMap((key) => stats.filter((stat) => stat.key === key))
}

/** The religious congregation counts, in display order (the Religious Congregations strip). */
export const toCongregationStats = (counts: DashboardCounts): DashboardStat[] => {
  const stats = toDashboardStats(counts)
  return CONGREGATION_KEYS.flatMap((key) => stats.filter((stat) => stat.key === key))
}

/** The clergy and religious counts, in display order (the four tiles of the Clergy And Religious row). */
export const toClergyStats = (counts: DashboardCounts): DashboardStat[] => {
  const stats = toDashboardStats(counts)
  return CLERGY_KEYS.flatMap((key) => stats.filter((stat) => stat.key === key))
}

/** The clergy and religious counts with their share of the total, for the distribution bars (real counts only; whole percents of the total, all zero when there is nobody). */
export const toClergyBreakdown = (counts: DashboardCounts): DashboardBreakdown => {
  const rows = [
    { name: 'Pastors', value: counts.pastors },
    { name: 'Religious Men', value: counts.religiousMen },
    { name: 'Religious Women', value: counts.religiousWomen },
    { name: 'Seminarians', value: counts.seminarians },
  ]
  const total = rows.reduce((sum, row) => sum + row.value, 0)
  return { total, items: rows.map((row) => ({ ...row, percent: total > 0 ? Math.round((row.value / total) * 100) : 0 })) }
}

/** The second line of a birthday row: the role and the age reached on the day. */
export const birthdayDetail = (birthday: DashboardBirthday): string => `${birthday.roleName}, Turning ${String(birthday.turningAge)}`

/** The second line of a jubilee row: the role and the anniversary date. */
export const jubileeDetail = (jubilee: DashboardJubilee): string => `${jubilee.roleName}, Anniversary On ${formatDate(jubilee.anniversaryDate)}`

/** The badge of a jubilee: its name and the years ('Silver Jubilee, 25 Years'). */
export const jubileeBadge = (jubilee: DashboardJubilee): string => `${jubilee.jubileeName} Jubilee, ${String(jubilee.years)} Years`

/** The period line of an announcement: from its start date to its end date, or 'No End' when it has none. */
export const announcementPeriod = (announcement: DashboardAnnouncement): string =>
  `${formatDate(announcement.dateFrom)} To ${announcement.dateTo === null ? 'No End' : formatDate(announcement.dateTo)}`

/** The Schools card from the legacy answer: a missing figure is 0 (the legacy procedure leaves out a sum with no school behind it). */
export const toDashboardSchools = (data: LegacyDashboardSchools | null | undefined): DashboardSchools => ({
  catholicSchools: toNumberOrUndefined(data?.CatholicSchoolCount) ?? 0,
  usingOptionC: toNumberOrUndefined(data?.CatholicSchoolCustomers) ?? 0,
  sharingData: toNumberOrUndefined(data?.CatholicSchoolsSharingWithDiocese) ?? 0,
  students: toNumberOrUndefined(data?.CatholicEnrollment) ?? 0,
})

/** The steps of the setup card, from the real counts: a step is done once its first record exists. */
export const toSetupSteps = (counts: DashboardCounts): DashboardSetupStep[] => [
  { key: 'Vicariates', label: 'Create A Deanery', action: 'Add Deanery', to: '/add-vicariate', done: counts.vicariates > 0 },
  { key: 'Parishes', label: 'Register A Parish', action: 'Add Parish', to: '/add-parish', done: counts.parishes > 0 },
  { key: 'Pastors', label: 'Add A Pastor', action: 'Add Pastor', to: '/add-priest', done: counts.pastors > 0 },
  { key: 'Institutes', label: 'Add An Institute', action: 'Add Institute', to: '/add-institute', done: counts.institutes > 0 },
]

/** The four categories of the Clergy And Religious donut, in display order, with their real counts and shares (a category of zero stays in the list). */
export const toClergySegments = (counts: DashboardCounts): DashboardClergySegment[] => {
  const keys = ['pastors', 'religiousMen', 'religiousWomen', 'seminarians'] as const
  return toClergyBreakdown(counts).items.map((item, index) => {
    const key = keys[index] ?? 'pastors'
    return { key, label: item.name, value: item.value, display: formatCount(item.value), percentLabel: `${String(item.percent)}%`, to: STAT_ROUTES[key] }
  })
}

/** The five metrics of Community And Operations: a figure the API could not give (`null`) is unavailable, a real zero is a zero. */
export const toCommunityMetrics = (counts: DashboardCounts): DashboardMetric[] => {
  const rows: { key: keyof DashboardCounts; label: string }[] = [
    { key: 'staff', label: 'Staff' },
    { key: 'members', label: 'Members' },
    { key: 'families', label: 'Families' },
    { key: 'ministryBodies', label: 'Ministry Bodies' },
    { key: 'programs', label: 'Programs' },
  ]
  return rows.map(({ key, label }) => {
    const value = counts[key]
    return { key, label, display: value === null ? null : formatCount(value), zero: value === 0, to: STAT_ROUTES[key] }
  })
}

/** The month ("Nov") and day ("26") of an ISO date for a date tile; blanks when there is no real date. */
const toDateTile = (iso: string): { month: string; day: string } => {
  const part = isoDatePart(iso)
  return part === '' ? { month: '', day: '' } : { month: monthName(toNumberOrUndefined(part.slice(5, 7)) ?? 0, 'short'), day: part.slice(8, 10) }
}

/** The rows of the Birthdays card. */
export const toBirthdayRows = (items: DashboardBirthday[]): DashboardDateRow[] =>
  items.map((birthday) => ({ key: `${birthday.name}-${birthday.nextBirthday}`, ...toDateTile(birthday.nextBirthday), title: birthday.name, detail: birthdayDetail(birthday) }))

/** The rows of the Jubilees card. */
export const toJubileeRows = (items: DashboardJubilee[]): DashboardDateRow[] =>
  items.map((jubilee) => ({ key: `${jubilee.name}-${jubilee.anniversaryDate}`, ...toDateTile(jubilee.anniversaryDate), title: jubilee.name, detail: `${jubileeBadge(jubilee)}, ${jubilee.roleName}` }))

/** The rows of the Latest Announcements card; the note is the announcement's text without its markup (the text is rich text since 2026-12-11, or plain text saved before). */
export const toAnnouncementRows = (items: DashboardAnnouncement[]): DashboardDateRow[] =>
  items.map((announcement) => ({
    key: String(announcement.id),
    id: `txtDashboardAnnouncementTitle${String(announcement.id)}`,
    ...toDateTile(announcement.dateFrom),
    title: announcement.title,
    detail: `${announcementPeriod(announcement)}, Posted To ${announcement.postTo}`,
    note: richTextToPlain(announcement.content),
  }))

/** A day as "Nov 24, 2026" (month name, day, year) from an ISO date; "-" when there is no real date. */
export const formatPostedDate = (iso: string): string => {
  const part = isoDatePart(iso)
  const year = isoYear(part)
  const month = monthName(toNumberOrUndefined(part.slice(5, 7)) ?? 0, 'short')
  return part === '' || year === undefined || month === '' ? '-' : `${month} ${String(toNumberOrUndefined(part.slice(8, 10)) ?? 0)}, ${String(year)}`
}

/** The route of the Institution Report (menu feature 75): the Institutions card opens it and shows only to a role that may read it. */
export const INSTITUTION_REPORT_PATH = '/reports/institutions'

/** The status and owner figures of the Institutions card (from the API only; nothing is computed but the labels). */
export const toInstitutionFigures = (data: DashboardInstitutions): DashboardInstitutionFigure[] => [
  { key: 'total', label: 'Institutions', value: data.total },
  { key: 'active', label: 'Active', value: data.active },
  { key: 'closed', label: 'Closed', value: data.closed },
  { key: 'dioceseOwned', label: 'Diocese Owned', value: data.dioceseOwned },
  { key: 'parishOwned', label: 'Parish Owned', value: data.parishOwned },
  { key: 'congregationOwned', label: 'Congregation Owned', value: data.congregationOwned },
  { key: 'independentOwned', label: 'Independent Catholic', value: data.independentOwned },
]

/** The type figures of the Institutions card: the top types of the API, then "Other". */
export const toInstitutionTypeFigures = (data: DashboardInstitutions): DashboardInstitutionFigure[] =>
  data.types.map((type) => ({ key: type.institutionTypeId === null ? 'other' : `type${String(type.institutionTypeId)}`, label: type.institutionTypeName, value: type.institutionCount }))
