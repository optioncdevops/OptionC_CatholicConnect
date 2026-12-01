import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Donation lists

/** The donor types of a donation (1 Individual, 2 Group). */
export type DonorTypeId = 1 | 2

/**
 * The filters of the three donation lists (`Donation/GetOnline`, `GetInHand`, `GetCheques`): the donor type, the donor (type 1) or the group
 * (type 2) in `donatedBy`, the event (`0` = organisation donations only), the shown status of the event and the date range (`yyyy-MM-dd`, inclusive).
 */
export interface DonationListFilter {
  donorTypeId: DonorTypeId
  donatedBy?: number
  eventId?: number
  eventStatusId?: number
  dateFrom?: string
  dateTo?: string
}

/** The query of a donation list: the paged query plus the filters (`search` is ignored by the API). */
export type DonationListQuery = PageQuery & DonationListFilter

/** A page of a donation list with the sum of `amount` over every row of the filter, not only the page. */
export interface DonationPage<T> extends PagedResult<T> {
  totalAmount: number
}

/** A row of the Online Cash tab (`Donation/GetOnline`): paid online donations summed per donor and event (type 1) or per group, member and event (type 2). */
export interface OnlineDonation {
  donorId: number
  groupId: number | null
  groupName: string
  donorName: string
  email: string
  eventId: number
  eventName: string
  isOrgDonation: boolean
  amount: number
  donationCount: number
}

/** The query of the Donation History dialog (`Donation/GetOnlineHistory`): one row of the Online Cash list and the list's date filter. */
export interface OnlineHistoryQuery {
  donorTypeId: DonorTypeId
  donorId: number
  groupId?: number
  eventId: number
  dateFrom?: string
  dateTo?: string
}

/** One paid online donation of the history, oldest first. */
export interface OnlineHistoryItem {
  donationId: number
  donatedOn: string | null
  amount: number
  paymentMethod: string | null
}

/** What can be reversed of an online donation (`Payment/GetReversal`): the full amount only, voided before settlement or refunded after. */
export interface PaymentReversal {
  donationId: number
  amount: number
  paymentStatusId: number
  /** 1 Card, 2 eCheck. */
  methodType: number
  hasReversal: boolean
  /** A void or refund is in progress (another request holds the server's claim); neither button applies. */
  isPending: boolean
  canVoid: boolean
  canRefund: boolean
}

/** The answer of `Payment/Void` and `Payment/Refund` (a 422 carries MattMoney's `providerMessage` too). */
export interface PaymentReversed {
  refundId: number
  paymentStatusId: number
  providerMessage: string | null
}

/** Void or Refund. */
export type ReversalKind = 'void' | 'refund'

/** The Donation History of one row of the Online Cash list, returned whole, with its grand total. */
export interface OnlineHistory {
  items: OnlineHistoryItem[]
  totalAmount: number
}

/** A row of the In-Hand Cash/Gifts tab (`Donation/GetInHand`): a cash donation, a gift line or an approved cheque; `quantity` null for cash and cheques. */
export interface InHandDonation {
  inHandId: number
  lineId: number | null
  eventId: number
  eventName: string
  isOrgDonation: boolean
  categoryName: string
  groupId: number | null
  groupName: string
  donorId: number
  donorName: string
  email: string
  phoneNumber: string | null
  donationTypeId: number
  giftName: string
  isInKind: boolean
  quantity: number | null
  amount: number
  description: string | null
  donatedOn: string | null
}

/** A row of the Checks Cleared tab (`Donation/GetCheques`): every cheque, `statusId` 0 Submitted, 1 Approved, 2 Rejected. */
export interface Cheque {
  chequeId: number
  inHandId: number
  eventId: number
  eventName: string
  isOrgDonation: boolean
  categoryName: string
  groupId: number | null
  groupName: string
  donorId: number
  donorName: string
  email: string
  chequeNumber: string
  submittedOn: string | null
  chequeDate: string | null
  description: string | null
  amount: number
  statusId: number
  reason: string | null
}

/** The body of `Donation/SetChequeStatus`: approve, or reject with a reason. */
export interface ChequeStatusInput {
  chequeId: number
  approve: boolean
  reason: string
}

/** The values of the Check Reject Reason dialog. */
export interface ChequeRejectFormValues {
  reason: string
}

/** The values of the filter bar of the Donation List, as the controls hold them (ids as text, `''` = All). */
export interface DonationFilterValues {
  eventStatusId: string
  donorTypeId: string
  donorId: string
  groupId: string
  eventId: string
  dateFrom: string
  dateTo: string
}

//#endregion

//#region Single donor

/** The donor block of the single donor view; the state and country are empty when none is stored. */
export interface DonationDonor {
  userId: number
  firstName: string
  lastName: string
  email: string
  phoneNumber: string | null
  physicalAddress1: string | null
  physicalAddress2: string | null
  physicalCity: string | null
  physicalStateName: string | null
  physicalZipCode: string | null
  physicalCountryName: string | null
  hasPhoto: boolean
}

/** One donation of the single donor view (`sourceId` 1 online, 2 in hand); online rows are paid ones, checks approved ones, a gift counts with its estimate. */
export interface DonationRow {
  sourceId: number
  recordId: number
  lineId: number | null
  donorId: number
  donorName: string
  email: string
  phoneNumber: string | null
  eventId: number
  eventName: string
  isOrgDonation: boolean
  organizationName: string
  categoryName: string
  groupId: number | null
  groupName: string
  donatedOn: string | null
  donationTypeId: number
  donationTypeName: string
  isInKind: boolean
  giftName: string
  quantity: number | null
  chequeNumber: string | null
  amount: number
}

/** The query of `Donation/GetDonorDonations` (sorted by `date`, newest first by default). */
export interface DonorDonationsQuery extends PageQuery {
  donorId: number
}

/** The answer of `Donation/GetDonorDonations`: the donor and one page of the donations with the total. */
export interface DonorDonations {
  donor: DonationDonor
  donations: DonationPage<DonationRow>
}

/** What the single donor view receives in `location.state` (rule F-22). */
export interface DonorDonationsRouteState {
  donorId: number
}

//#endregion

//#region In hand

/** A donor of the in-hand pickers; `name` is "Last, First". */
export interface InHandDonor {
  userId: number
  name: string
  email: string
}

/** A group of the in-hand pickers (a group of the organisation with at least one joined member). */
export interface InHandGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** A fund-raising, not-deleted event of the in-hand form. */
export interface InHandEvent {
  eventId: number
  eventName: string
  startDate: string | null
  endDate: string | null
  statusId: number
  isDeleted: boolean
}

/** A category of the in-hand form (the organisation's and the global ones). */
export interface InHandCategory {
  categoryId: number
  categoryName: string
  isGlobal: boolean
}

/** The pickers of the in-hand form and of the Donation List filters (`InHand/GetFormData`), each returned whole. */
export interface InHandFormData {
  donors: InHandDonor[]
  groups: InHandGroup[]
  events: InHandEvent[]
  categories: InHandCategory[]
}

/** An offered item of an event (`InHand/GetEventItems`); none means the gift of the event is a free-text gift. */
export interface InHandEventItem {
  itemId: number
  itemName: string
  requiredQuantity: number
}

/** An event of the Donation List filter (`Event/GetPicker?includeDeleted=true`). */
export interface DonationEventOption {
  eventId: number
  eventName: string
  startDate: string | null
  endDate: string | null
  statusId: number
  isDeleted: boolean
}

/** An in-kind line of the body of `InHand/Create`: the item by its id, never by position. */
export interface InHandLineInput {
  itemId: number
  quantity: number
  estimatedAmount: number
}

/** The body of `InHand/Create` (the receiver is the signed-in Admin; no organisation, receiver or creator field). */
export interface InHandInput {
  isNewDonor: boolean
  donorTypeId: DonorTypeId
  donorId: number | null
  groupId: number | null
  firstName: string
  lastName: string
  email: string
  phoneNumber: string
  isOrgDonation: boolean
  eventId: number | null
  categoryId: number | null
  donationTypeId: number
  amount: number
  chequeNumber: string
  accountNumber: string
  chequeDate: string | null
  giftType: string
  giftQuantity: number | null
  lines: InHandLineInput[]
  description: string
}

/** The answer of `InHand/Create` (outcome 1 saved, 6 saved on the existing account of the e-mail). */
export interface InHandCreated {
  outcome: number
  inHandId: number
  donorId: number
}

/** Who gave: an existing donor or a new one. */
export type DonationFrom = 'existing' | 'new'

/** What the donation is for: an event or the organisation (a category). */
export type DonationFor = 'event' | 'organization'

/** An in-kind line of the form: the item, its required quantity, and what the Admin typed. */
export interface InHandLineFormValues {
  itemId: number
  itemName: string
  requiredQuantity: number
  quantity: number | undefined
  estimatedAmount: number | undefined
}

/** The values of the in-hand form: ids as select text, the donor type and the donation type as `'1'` / `'2'` / `'3'`, amounts as numbers. */
export interface InHandFormValues {
  donationFrom: DonationFrom
  donorTypeId: string
  donorId: string
  groupId: string
  memberId: string
  firstName: string
  lastName: string
  email: string
  phoneNumber: string
  donationFor: DonationFor
  eventId: string
  categoryId: string
  donationTypeId: string
  amount: number | undefined
  chequeNumber: string
  accountNumber: string
  chequeDate: string
  giftType: string
  giftQuantity: number | undefined
  lines: InHandLineFormValues[]
  description: string
}

//#endregion
