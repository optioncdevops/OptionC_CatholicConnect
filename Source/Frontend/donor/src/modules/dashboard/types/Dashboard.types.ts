import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import type { SignInAnswer } from '@app/types/session'

/** The answer of `Authentication/GetSession`: the signed-in user, the roles and the menu of the current role, read fresh by the API (no new token). */
export type SessionAnswer = Omit<SignInAnswer, 'token' | 'expiresAt'>

//#region Shared rows

/** The money of a dashboard (`DashboardAmountResult`): this calendar year, all time, and the gifts (count and estimated amount, all time). */
export interface DashboardAmount {
  yearToDateAmount: number
  overallAmount: number
  giftQuantity: number
  giftAmount: number
}

/** An event with its goal and raised amount (`DashboardEventAmountResult`). */
export interface DashboardEventAmount {
  eventId: number
  eventName: string
  startDate: string | null
  targetAmount: number
  raisedAmount: number
}

//#endregion

//#region Donor dashboard

/** The cards of the Donor dashboard. */
export interface DonorDashboardTotals extends DashboardAmount {
  activeEventCount: number
  commitmentCount: number
}

/** One of the 10 newest counted donations of the donor (`sourceId` 1 online, 2 in hand). */
export interface DashboardDonation {
  sourceId: number
  recordId: number
  lineId: number
  eventId: number
  eventName: string | null
  isOrgDonation: boolean
  organizationId: number | null
  organizationName: string | null
  groupId: number | null
  groupName: string | null
  donationTypeId: number
  /** "By CC", "By eCheck", "By Cash", "By Gift", "By Cheque"; empty when unknown. */
  paymentMethod: string | null
  donatedOn: string | null
  amount: number
}

/** The kind of a commitment row: 1 an item pledge (`commitmentId` set), 2 a money pledge (`donationId` set). */
export type DashboardCommitmentKindId = 1 | 2

/** One of the 10 newest commitments of the donor (the columns of My Commitments). */
export interface DashboardCommitment {
  kindId: DashboardCommitmentKindId
  commitmentId: number
  donationId: number
  eventId: number
  eventName: string
  organizationName: string
  donorTypeId: number
  groupId: number | null
  groupName: string | null
  itemId: number | null
  giftName: string
  committedQuantity: number | null
  committedOn: string | null
  amount: number | null
}

/** An event shared in a group the donor has joined (top 5, newest first). */
export interface DashboardEventInvitation {
  sharedId: number
  eventId: number
  eventName: string
  groupId: number
  groupName: string
  invitedBy: string | null
  sharedOn: string | null
}

/** `Dashboard/GetDonorDashboard`. The event figures and lists (Active Events, invitations, upcoming events) are the token organisation's only. */
export interface DonorDashboard {
  totals: DonorDashboardTotals
  recentDonations: DashboardDonation[]
  recentCommitments: DashboardCommitment[]
  eventInvitations: DashboardEventInvitation[]
  /** The next fund-raising events of the organisation (at most 6: 5 shown, a sixth switches on View More). */
  upcomingEvents: DashboardEventAmount[]
}

/** The commitment to delete: exactly one of the two ids (`Commitment/DeleteMine`). */
export type DashboardCommitmentDeleteTarget = { commitmentId: number } | { donationId: number }

/** One row of the donor's failed donations (`Giving/GetFailedDonations`): a rejected online donation or a rejected in-hand check. */
export interface DashboardFailedDonation {
  recordId: number
  eventId: number
  eventName: string
  organizationName: string
  categoryName: string
  referenceId: string
  chequeNumber: string
  chequeDate: string | null
  failedReason: string
  failedOn: string | null
  amount: number
}

/** The query of `Giving/GetFailedDonations`: `listKind` 1 Online Donations, 2 In-Hand Checks. */
export interface DashboardFailedDonationQuery extends PageQuery {
  listKind: number
}

export type DashboardFailedDonationPage = PagedResult<DashboardFailedDonation>

/** The answer of `Wishlist/GetCount`. */
export interface DashboardWishlistCount {
  wishlistCount: number
}

//#endregion

//#region Admin dashboard

/** The counters of the Admin dashboard; `licenceDaysLeft` is null when the licence has no end date (negative when it has ended). */
export interface AdminDashboardCounts {
  donorsYearToDate: number
  donorsOverall: number
  retentionYearToDate: number
  retentionOverall: number
  eventsYearToDate: number
  eventsOverall: number
  licenceDaysLeft: number | null
}

/** One of the top donors of the organisation (at most 6 come back, 5 are shown). */
export interface DashboardTopDonor {
  donorId: number
  donorName: string
  phoneNumber: string | null
  email: string | null
  estimatedGiftsValue: number
  fundsRaised: number
}

/** One point of the chart: the amount raised by an event from 1 January to the end of the month (cumulative). */
export interface DashboardChartPoint {
  eventId: number
  eventName: string
  monthNumber: number
  amount: number
}

/** `Dashboard/GetAdminDashboard`. */
export interface AdminDashboard {
  funds: DashboardAmount
  counts: AdminDashboardCounts
  nextEvent: DashboardEventAmount | null
  upcomingEvents: DashboardEventAmount[]
  topDonors: DashboardTopDonor[]
  targetExceeded: DashboardEventAmount[]
  chart: DashboardChartPoint[]
}

//#endregion

//#region Notifications

/** An open, unread group invitation of the donor. */
export interface DashboardNotification {
  groupId: number
  groupName: string
  invitedOn: string | null
}

/** `Dashboard/GetNotifications`: at most 20 items, newest first, and the count of all of them. */
export interface DashboardNotifications {
  items: DashboardNotification[]
  totalCount: number
}

//#endregion
