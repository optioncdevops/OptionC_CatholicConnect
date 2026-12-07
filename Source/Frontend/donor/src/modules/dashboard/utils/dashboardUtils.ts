import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { Datum, LineSeries } from '@app/components/charts'
import type { TableState } from '@app/components/dataTable'
import { toLoginResult, type LoginResult } from '@app/services/authService'
import { formatDate, monthName } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import type {
  DashboardChartPoint, DashboardCommitment, DashboardCommitmentDeleteTarget, DashboardDonation, DashboardEventAmount, SessionAnswer,
} from '../types/Dashboard.types'

/**
 * The display limits of the dashboard: the licence alert opens when the organisation's Donor licence ends within `licenceAlertDays` days or has
 * ended (legacy, I 2.2); a table shows `tableRows` of the rows the API sends and "View More" when `moreRowsAt` came back.
 */
export const DASHBOARD_LIMITS = Object.freeze({ licenceAlertDays: 10, tableRows: 5, moreRowsAt: 6 } as const)

/**
 * The fixed texts of the dashboard dialogs (the dashboard has no form; there is no field rule). The confirmation is the one of My Commitments;
 * the access permission texts are the legacy ones (I 2.2, kept as the legacy wording, P7-26) with the organisation name of the session.
 */
export const DASHBOARD_MESSAGES = Object.freeze({
  deleteCommitmentQuestion: 'Are you sure to delete this Commitment? This cannot be undone.',
  wishlistQuestion: 'Would you like to review your wishlist now?',
  accessExpiring: (organization: string, days: number) =>
    `Your ${organization} organization access permission will be expired within ${String(days)} days. Please contact Administrator.`,
  accessExpired: (organization: string) => `Your ${organization} organization access permission is expired. Please contact Administrator.`,
  organizationNote: 'The rows marked Organization refer to the organization donations.',
})

/** True when the licence alert is due: the licence has an end date and it ends within the alert days (negative = already ended). */
export const isLicenceAlertDue = (daysLeft: number | null | undefined): daysLeft is number =>
  typeof daysLeft === 'number' && daysLeft <= DASHBOARD_LIMITS.licenceAlertDays

/** The routes the dashboard links to (the pages of phases 1 to 6). Event details, the pledge page and Make Donation take their ids in `location.state`. */
export const DASHBOARD_PATHS = Object.freeze({
  events: '/events',
  eventDetails: '/event-details',
  upcomingEvents: '/upcoming-events',
  myCommitments: '/my-commitments',
  pledge: '/my-commitments/pledge',
  donation: '/donation',
  myGiving: '/my-giving',
  wishlist: '/wishlist',
  failedDonations: '/failed-donation',
  donors: '/donors',
  topDonors: '/top-donor-list',
  donorDonations: '/donations/donor',
  groups: '/groups',
} as const)

/** The roles of the Donor app (`Donor.Role`; the SuperAdmin role was retired, script 070). */
export const DASHBOARD_ROLES = Object.freeze({ admin: 2, donor: 3 } as const)

/** The lists of the failed donations dialog (the API's `listKind`). */
export const FAILED_LIST_IDS = Object.freeze({ online: 1, cheque: 2 } as const)

/** The kinds of a commitment row (the API's `kindId`, as My Commitments): an item pledge or a money pledge. */
export const COMMITMENT_KIND_IDS = Object.freeze({ item: 1, money: 2 } as const)

/** The refreshed session to keep: the current token with the user, roles and menu the API read fresh (shared mapping). */
export const toRefreshedSession = (token: string, answer: SessionAnswer): LoginResult => toLoginResult({ ...answer, token, expiresAt: '' })

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A text cell: `-` when empty. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

//#region Donor dashboard

/** The event of a donation, or the organisation name for an organisation donation. */
export const donationTarget = (row: DashboardDonation): string => orDash(row.isOrgDonation ? row.organizationName : row.eventName)

/** The stable key of a donation row (online or in hand, the record and its line). */
export const donationRowKey = (row: DashboardDonation): string => `${String(row.sourceId)}-${String(row.recordId)}-${String(row.lineId)}`

/** The donut of the recent donations: one slice per donation, numbered so that two donations to one event stay apart. */
export const toDonationSlices = (rows: readonly DashboardDonation[]): Datum[] =>
  rows.map((row, index) => ({ name: `${String(index + 1)}. ${donationTarget(row)} (${formatDate(row.donatedOn)})`, value: row.amount }))

/** True for an item pledge (false for a money pledge). */
export const isItemPledge = (row: DashboardCommitment): boolean => row.kindId === COMMITMENT_KIND_IDS.item

/** The stable key of a commitment row (its kind and its pledge or donation id). */
export const commitmentRowKey = (row: DashboardCommitment): string =>
  `${String(row.kindId)}-${String(isItemPledge(row) ? row.commitmentId : row.donationId)}`

/** The id to delete a commitment by: the commitment of an item pledge, the donation of a money pledge. */
export const toDeleteTarget = (row: DashboardCommitment): DashboardCommitmentDeleteTarget =>
  (isItemPledge(row) ? { commitmentId: row.commitmentId } : { donationId: row.donationId })

//#endregion

//#region Admin dashboard

/** The rows a dashboard table shows (5 of the 6 the API sends). */
export const firstRows = <T>(rows: readonly T[]): T[] => rows.slice(0, DASHBOARD_LIMITS.tableRows)

/** True when the API sent a sixth row, so "View More" is shown. */
export const hasMoreRows = (rows: readonly unknown[]): boolean => rows.length >= DASHBOARD_LIMITS.moreRowsAt

/** The title of the top donors card with the number of donors it shows ("Top 5 Donors"); "Top Donors" when there is none. */
export const topDonorsTitle = (shown: number): string => (shown > 0 ? `Top ${String(shown)} Donors` : 'Top Donors')

/** The second line of the next-event card: the start date, the goal and the amount raised so far. */
export const nextEventHint = (event: DashboardEventAmount): string =>
  `Starts ${formatDate(event.startDate)} · Goal ${formatMoney(event.targetAmount)} · Raised ${formatMoney(event.raisedAmount)}`

/** The scale of a Target Exceeded bar: the larger of the goal and the raised amount, so both bars are drawn to the same scale. */
export const eventAmountScale = (event: DashboardEventAmount): number => Math.max(event.targetAmount, event.raisedAmount, 1)

/** The months of the chart: January to the last month the API sent (the current month). */
export const chartMonths = (points: readonly DashboardChartPoint[]): string[] => {
  const last = points.reduce((max, point) => Math.max(max, point.monthNumber), 0)
  return Array.from({ length: last }, (_, index) => monthName(index + 1))
}

/** One line per event (in the API's order), one cumulative amount per month from January. */
export const toChartSeries = (points: readonly DashboardChartPoint[]): LineSeries[] => {
  const months = chartMonths(points).length
  const lines = new Map<number, LineSeries>()
  for (const point of points) {
    const line = lines.get(point.eventId) ?? { key: `event${String(point.eventId)}`, name: point.eventName, values: Array.from({ length: months }, () => 0) }
    line.values[point.monthNumber - 1] = point.amount
    lines.set(point.eventId, line)
  }
  return [...lines.values()]
}

//#endregion
