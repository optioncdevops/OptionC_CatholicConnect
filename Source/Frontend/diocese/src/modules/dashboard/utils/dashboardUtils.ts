import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { DashboardSchools, LegacyDashboardSchools } from '../types/Dashboard.types'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardAnnouncement, DashboardBirthday, DashboardCounts, DashboardJubilee, DashboardStat } from '../types/Dashboard.types'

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

/** The count cards of the dashboard: every count as text, "-" for a count the API could not give (`null`). */
export const toDashboardStats = (counts: DashboardCounts): DashboardStat[] =>
  STAT_LABELS.map(({ key, label }) => ({ key, label, value: counts[key] === null ? NO_FIGURE : String(counts[key]) }))

/** The second line of a birthday row: the role and the age reached on the day. */
export const birthdayDetail = (birthday: DashboardBirthday): string => `${birthday.roleName}, Turning ${String(birthday.turningAge)}`

/** The second line of a jubilee row: the role and the anniversary date. */
export const jubileeDetail = (jubilee: DashboardJubilee): string => `${jubilee.roleName}, Anniversary On ${formatDate(jubilee.anniversaryDate)}`

/** The badge of a jubilee: its name and the years ("Silver Jubilee, 25 Years"). */
export const jubileeBadge = (jubilee: DashboardJubilee): string => `${jubilee.jubileeName} Jubilee, ${String(jubilee.years)} Years`

/** The period line of an announcement: from its start date to its end date, or "No End" when it has none. */
export const announcementPeriod = (announcement: DashboardAnnouncement): string =>
  `${formatDate(announcement.dateFrom)} To ${announcement.dateTo === null ? 'No End' : formatDate(announcement.dateTo)}`

/** The Schools card from the legacy answer: a missing figure is 0 (the legacy procedure leaves out a sum with no school behind it). */
export const toDashboardSchools = (data: LegacyDashboardSchools | null | undefined): DashboardSchools => ({
  catholicSchools: toNumberOrUndefined(data?.CatholicSchoolCount) ?? 0,
  usingOptionC: toNumberOrUndefined(data?.CatholicSchoolCustomers) ?? 0,
  sharingData: toNumberOrUndefined(data?.CatholicSchoolsSharingWithDiocese) ?? 0,
  students: toNumberOrUndefined(data?.CatholicEnrollment) ?? 0,
})
