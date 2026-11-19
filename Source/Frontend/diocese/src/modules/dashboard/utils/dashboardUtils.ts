import { formatDate } from '@app/utilities/dateFormat'
import type { Datum } from '@app/components/charts'
import type { DashboardAnnouncement, DashboardBirthday, DashboardCounts, DashboardJubilee, DashboardStat, DashboardStatGroup } from '../types/Dashboard.types'

/** The page title of the dashboard (and the title of its failed-load alert). */
export const DASHBOARD_TITLE = 'Dashboard'

/** What a count card shows when the figure is unknown (the Parish portal tables are not there). */
const NO_FIGURE = '-'

/** The cards of the count grid in display order: the key of the count and the card label. */
const STAT_LABELS: readonly { key: keyof DashboardCounts; label: string }[] = [
  { key: 'parishes', label: 'Parishes' },
  { key: 'missionParishes', label: 'Mission Parishes' },
  { key: 'vicariates', label: 'Vicariates' },
  { key: 'pastors', label: 'Pastors' },
  { key: 'staff', label: 'Staff' },
  { key: 'religiousMen', label: 'Religious Men' },
  { key: 'religiousWomen', label: 'Religious Women' },
  { key: 'seminarians', label: 'Seminarians' },
  { key: 'institutes', label: 'Institutes' },
  { key: 'ministryBodies', label: 'Ministry Bodies' },
  { key: 'programs', label: 'Programs' },
  { key: 'families', label: 'Families' },
  { key: 'members', label: 'Members' },
]

/** The module a count card opens, for the counts the app has a page for. */
const STAT_ROUTES: Partial<Record<keyof DashboardCounts, string>> = {
  parishes: '/parishes',
  missionParishes: '/mission-parishes',
  vicariates: '/vicariates',
  institutes: '/institutes',
  pastors: '/priests',
}

/** The counts of the structure of the diocese, then those of its people (the two groups of the grid). */
const STAT_GROUPS: readonly { title: string; keys: readonly (keyof DashboardCounts)[] }[] = [
  { title: 'Diocesan Structure', keys: ['parishes', 'missionParishes', 'vicariates', 'institutes'] },
  { title: 'Clergy And Religious', keys: ['pastors', 'religiousMen', 'religiousWomen', 'seminarians'] },
  { title: 'Community And Operations', keys: ['staff', 'members', 'families', 'ministryBodies', 'programs'] },
]

/** The count cards of the dashboard: every count as text, "-" for a count the API could not give (`null`). */
export const toDashboardStats = (counts: DashboardCounts): DashboardStat[] =>
  STAT_LABELS.map(({ key, label }) => ({ key, label, value: counts[key] === null ? NO_FIGURE : String(counts[key]), to: STAT_ROUTES[key] }))

/** The count cards in their two groups. */
export const toDashboardStatGroups = (counts: DashboardCounts): DashboardStatGroup[] => {
  const stats = toDashboardStats(counts)
  return STAT_GROUPS.map(({ title, keys }) => ({ title, stats: keys.flatMap((key) => stats.filter((stat) => stat.key === key)) }))
}

/** The people of the diocese's clergy and religious life, as the bars of the distribution chart (real counts only). */
export const toClergyDistribution = (counts: DashboardCounts): Datum[] => [
  { name: 'Pastors', value: counts.pastors },
  { name: 'Religious Men', value: counts.religiousMen },
  { name: 'Religious Women', value: counts.religiousWomen },
  { name: 'Seminarians', value: counts.seminarians },
]

/** The second line of a birthday row: the role and the age reached on the day. */
export const birthdayDetail = (birthday: DashboardBirthday): string => `${birthday.roleName}, Turning ${String(birthday.turningAge)}`

/** The second line of a jubilee row: the role and the anniversary date. */
export const jubileeDetail = (jubilee: DashboardJubilee): string => `${jubilee.roleName}, Anniversary On ${formatDate(jubilee.anniversaryDate)}`

/** The badge of a jubilee: its name and the years ("Silver Jubilee, 25 Years"). */
export const jubileeBadge = (jubilee: DashboardJubilee): string => `${jubilee.jubileeName} Jubilee, ${String(jubilee.years)} Years`

/** The period line of an announcement: from its start date to its end date, or "No End" when it has none. */
export const announcementPeriod = (announcement: DashboardAnnouncement): string =>
  `${formatDate(announcement.dateFrom)} To ${announcement.dateTo === null ? 'No End' : formatDate(announcement.dateTo)}`
