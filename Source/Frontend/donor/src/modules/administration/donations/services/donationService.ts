import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Cheque, ChequeStatusInput, DonationEventOption, DonationListQuery, DonationPage, DonorDonations, DonorDonationsQuery, InHandCreated, InHandDonation, InHandEventItem,
  InHandFormData, InHandDonor, InHandInput, OnlineDonation, OnlineHistory, OnlineHistoryQuery, PaymentReversal, PaymentReversed, ReversalKind,
} from '../types/Donation.types'

const donationRoute = (action: string) => apiPath('donor', 'Donation', action)
const inHandRoute = (action: string) => apiPath('donor', 'InHand', action)
const eventRoute = (action: string) => apiPath('donor', 'Event', action)
const donorRoute = (action: string) => apiPath('donor', 'Donor', action)
const paymentRoute = (action: string) => apiPath('donor', 'Payment', action)

/**
 * The donations of the signed-in Admin's organisation (Donor API, `DonationController` and `InHandController`, Admin only; the organisation and
 * the receiver are the token's). The three lists are paged, sorted and filtered on the server (rule F-14) and carry the total of the whole
 * filter; ids travel in the query string of GET. Every method returns an `ApiResult` with the API's message (rule F-11), except `donorPhoto`,
 * which is the image itself.
 */
export const donationService = {
  /** The Online Cash tab: paid online donations summed per donor (or group and member) and event; `sortBy` `event` / `donor` / `amount`. */
  online: async (query: DonationListQuery): Promise<ApiResult<DonationPage<OnlineDonation>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationPage<OnlineDonation>>>(donationRoute('GetOnline'), { params: query })),

  /** The Donation History of one Online Cash row, returned whole, oldest first. */
  onlineHistory: async (query: OnlineHistoryQuery): Promise<ApiResult<OnlineHistory>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OnlineHistory>>(donationRoute('GetOnlineHistory'), { params: query })),

  /** What can be reversed of an online donation (404 for a cash, check or legacy donation). */
  reversal: async (donationId: number): Promise<ApiResult<PaymentReversal>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PaymentReversal>>(paymentRoute('GetReversal'), { params: { donationId } })),

  /** Voids (before settlement) or refunds (after) the full amount of an online donation through MattMoney. */
  reverse: async (kind: ReversalKind, donationId: number): Promise<ApiResult<PaymentReversed>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PaymentReversed>>(paymentRoute(kind === 'void' ? 'Void' : 'Refund'), { donationId })),

  /** The In-Hand Cash/Gifts tab: cash, gift lines and approved cheques; `sortBy` `date` / `event` / `donor` / `amount`. */
  inHand: async (query: DonationListQuery): Promise<ApiResult<DonationPage<InHandDonation>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationPage<InHandDonation>>>(donationRoute('GetInHand'), { params: query })),

  /** The Checks Cleared tab: every cheque, any status; `sortBy` `submitted` / `donor` / `amount` / `status`. */
  cheques: async (query: DonationListQuery): Promise<ApiResult<DonationPage<Cheque>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationPage<Cheque>>>(donationRoute('GetCheques'), { params: query })),

  /** Approves a submitted cheque, or rejects it with a reason. */
  setChequeStatus: async (input: ChequeStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(donationRoute('SetChequeStatus'), input)),

  /** One donor of the organisation and one page of the donor's donations (sorted by `date`), with the total. */
  donorDonations: async (query: DonorDonationsQuery): Promise<ApiResult<DonorDonations>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorDonations>>(donationRoute('GetDonorDonations'), { params: query })),

  /** A donor's photo (it needs the bearer token, so an `<img src>` cannot fetch it); a donor without a photo is a 404. */
  donorPhoto: async (donorId: number): Promise<Blob> =>
    await httpClient.get<Blob>(donorRoute('GetPhoto'), { params: { donorId }, responseType: 'blob', skipRetry: true }),

  /** The pickers of the in-hand form and of the list filters: donors, groups, fund-raising events and categories, each returned whole. */
  formData: async (): Promise<ApiResult<InHandFormData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InHandFormData>>(inHandRoute('GetFormData'))),

  /** The joined members of a group (the Group Member select). */
  groupMembers: async (groupId: number): Promise<ApiResult<InHandDonor[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InHandDonor[]>>(inHandRoute('GetGroupMembers'), { params: { groupId } })),

  /** The offered items of an event; an empty list means its gift is a free-text gift. */
  eventItems: async (eventId: number): Promise<ApiResult<InHandEventItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InHandEventItem[]>>(inHandRoute('GetEventItems'), { params: { eventId } })),

  /** Records an in-hand cash, gift or check donation (201, or 200 when a new donor's e-mail already had an account). */
  createInHand: async (input: InHandInput): Promise<ApiResult<InHandCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<InHandCreated>>(inHandRoute('Create'), input)),

  /** The organisation's fund-raising events, deleted ones included (the Events/Organization filter of the list). */
  eventPicker: async (): Promise<ApiResult<DonationEventOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationEventOption[]>>(eventRoute('GetPicker'), { params: { includeDeleted: true } })),
}
