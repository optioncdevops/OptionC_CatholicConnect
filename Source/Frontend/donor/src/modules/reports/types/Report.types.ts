import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Common

/** A page of a report list with the total of the whole filter (phase 2 `DonationPagedResult`): "Grand Total" or "Estimated Grand Total". */
export interface ReportPage<T> extends PagedResult<T> {
  totalAmount: number
}

/** The date range of a report (ISO `yyyy-MM-dd`, inclusive days; absent = no bound). */
export interface ReportDateFilter {
  dateFrom?: string
  dateTo?: string
}

/** 1 Cash / Online Transfers, 2 Gifts (the legacy tabs). */
export type ReportKind = 1 | 2

/** 1 Individual, 2 Group. */
export type ReportDonorType = 1 | 2

/** A state of `Lookup/GetStates` (the Donor State filter). */
export interface ReportState {
  id: number
  name: string
  code: string
}

/** An event of `Event/GetPicker` (the Events filter). */
export interface ReportEvent {
  eventId: number
  eventName: string
  statusId: number
  isDeleted: boolean
}

/** A category of `Category/GetPicker` (the organisation's and the global one). */
export interface ReportCategory {
  categoryId: number
  categoryName: string
  isGlobal: boolean
}

/** A donor of `InHand/GetFormData` (the Donor picker of Donation By Individuals). */
export interface ReportDonor {
  userId: number
  name: string
  email: string
}

/** A group of `InHand/GetFormData` (the Family Group picker of Donation By Family). */
export interface ReportGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** The pickers of `InHand/GetFormData` that the reports read (the answer carries events and categories too, not used here). */
export interface ReportFormData {
  donors: ReportDonor[]
  groups: ReportGroup[]
}

//#endregion

//#region Donor List and Top Donor List

/** The bounds of the Donor List range filters (`DonorReport/GetFilters`). */
export interface DonorReportBounds {
  eventsCount: number
  maxAmountDonated: number
  yearCount: number
}

/** The filters of the Donor List as the API reads them (absent = All). */
export interface DonorReportFilter extends ReportDateFilter {
  stateId?: number
  /** 0 Active, 1 Inactive; absent = All. */
  donorStatus?: number
  eventsFrom?: number
  eventsTo?: number
  amountFrom?: number
  amountTo?: number
  /** 0 = Below 1 Year. */
  associationYears?: number
}

/** `DonorReport/GetList`: the paged query plus the filters; `sortBy` `name` (default) / `joined` / `events` / `amount`. */
export type DonorReportQuery = PageQuery & DonorReportFilter

/** The filters of the Donor List as the page edits them (select values as text; `''` = All). */
export interface DonorReportFilterValues {
  stateId: string
  donorStatus: string
  eventsRange: string
  amountRange: string
  associationYears: string
  dateFrom: string
  dateTo: string
}

/** A row of the Donor List. */
export interface DonorReportRow {
  donorId: number
  donorName: string
  isOptionCUser: boolean
  genderName: string | null
  email: string | null
  phoneNumber: string | null
  address: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  invitedOn: string | null
  groupCount: number
  donatedEventCount: number
  associationYears: number
  fundsDonated: number
}

/** A row of the Top Donor List. */
export interface TopDonorRow {
  donorId: number
  donorName: string
  phoneNumber: string | null
  email: string | null
  estimatedGiftsValue: number
  fundsRaised: number
}

/** `DonorReport/GetTopDonors`: a page with the two totals of the whole list. */
export interface TopDonorPage extends PagedResult<TopDonorRow> {
  totalFunds: number
  totalGifts: number
}

/** The search and sort of a list that every export takes with its filters (no paging). */
export interface ReportSortQuery {
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** What the single donor view (`/donations/donor`) receives in `location.state` (rule F-22). */
export interface ReportDonorRouteState {
  donorId: number
}

//#endregion

//#region Donation reports

/** The filters every donation report shares. */
export interface DonationReportBaseFilter extends ReportDateFilter {
  kind: ReportKind
}

/** `DonationReport/GetEventBased` filters. */
export interface EventDonationFilter extends DonationReportBaseFilter {
  donorTypeId: ReportDonorType
  eventId?: number
  /** The shown status 1 to 4; absent = All. */
  eventStatusId?: number
}

/** `DonationReport/GetOrganizationBased` filters. */
export interface OrganizationDonationFilter extends DonationReportBaseFilter {
  donorTypeId: ReportDonorType
  categoryId?: number
}

/** `DonationReport/GetFamily` filters. */
export interface FamilyDonationFilter extends DonationReportBaseFilter {
  groupId: number
}

/** `DonationReport/GetIndividual` filters. */
export interface IndividualDonationFilter extends DonationReportBaseFilter {
  donorId: number
}

/** The filters of a donation report as the page edits them (select values as text; `''` = All). */
export interface DonationReportFilterValues {
  donorTypeId: string
  eventId: string
  eventStatusId: string
  categoryId: string
  groupId: string
  donorId: string
  dateFrom: string
  dateTo: string
}

/** A row of a donation report; the group totals come with the actions that group (over the whole filter, not the page). */
export interface DonationReportRow {
  /** 1 online, 2 in hand; with `recordId` and `lineId` the unique key of the row. */
  sourceId: number
  /** The online donation or the in-hand header. */
  recordId: number
  /** The gift line (0 when none). */
  lineId: number
  donorId: number
  donorName: string | null
  email: string | null
  phoneNumber: string | null
  eventId: number | null
  eventName: string | null
  isOrgDonation: boolean
  /** 0 for an event donation. */
  categoryId: number
  categoryName: string | null
  groupId: number | null
  groupName: string | null
  donatedAs: string | null
  isInKind: boolean
  giftType: string | null
  quantity: number | null
  donatedOn: string | null
  amount: number
  /** Event Based. */
  eventTotal?: number
  /** Organization Based. */
  categoryTotal?: number
  /** Event Based and Organization Based in Group mode. */
  groupTotal?: number
  /** Donation By Family. */
  relationName?: string | null
}

//#endregion

//#region Failed Donations

/** `FailedDonationReport/GetList` filters: 1 Online Donations, 2 Check Donations. */
export interface FailedReportFilter extends ReportDateFilter {
  listKind: number
}

/** A row of the Admin Failed Donations report. */
export interface FailedReportRow {
  recordId: number
  donorName: string | null
  email: string | null
  phoneNumber: string | null
  eventName: string | null
  categoryName: string | null
  isOrgDonation: boolean
  groupName: string | null
  donatedOn: string | null
  paymentType: string | null
  paymentStatusId: number | null
  paymentStatusName: string | null
  failedReason: string | null
  chequeNumber: string | null
  amount: number
}

//#endregion

//#region Donor Groups

/** A group of the Group picker (`GroupReport/GetGroups`). */
export interface GroupReportGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** `GroupReport/GetList` filter: one group, or absent for All. */
export interface GroupReportFilter {
  groupId?: number
}

/** A row of Donor Groups. */
export interface GroupReportRow {
  groupId: number
  groupName: string
  purpose: string | null
  isFamilyGroup: boolean
  activeCount: number
  inactiveCount: number
}

//#endregion
