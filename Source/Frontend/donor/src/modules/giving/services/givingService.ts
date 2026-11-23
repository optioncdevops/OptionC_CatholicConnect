import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  DonationEventImages, DonationForm, PaymentReturnInput, PaymentReturnResult, DonationSurvey, DonationSurveyInput, DonationInput, DonationSaved, DonationTarget, DonationValuesInput, FailedDonation, FailedDonationQuery, GivingPage, RecurringGiving,
  RecurringGivingQuery, ScheduleForm, ScheduleKey, ScheduleStopInput, SingleGiving, SingleGivingQuery,
} from '../types/Giving.types'

const route = (action: string) => apiPath('donor', 'Giving', action)
const eventRoute = (action: string) => apiPath('donor', 'EventDonor', action)
const surveyRoute = (action: string) => apiPath('donor', 'SurveyAnswer', action)
const accountRoute = (action: string) => apiPath('donor', 'PaymentAccount', action)

/**
 * Make Donation, My Giving and Failed Donations of the signed-in donor (Donor API, `GivingController`, Donor only; the donor is always the
 * token's user, the payment is taken by the server through its payment gateway). The lists are paged, sorted and filtered on the server (rule
 * F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const givingService = {
  /** The form of an event (`eventId`) or an organisation (`organizationId`): header, Pay enabled, joined groups, categories. */
  form: async (target: DonationTarget): Promise<ApiResult<DonationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationForm>>(route('GetDonationForm'), { params: target })),

  /** Saves a one-time donation (charged at once) or a scheduled / recurring donation (instalments Pending). */
  save: async (input: DonationInput): Promise<ApiResult<DonationSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<DonationSaved>>(route('SaveDonation'), input)),

  /** A schedule (`scheduleId`) or money pledge (`donationId`) of the caller for edit, with the form of its event or organisation. */
  schedule: async (key: ScheduleKey): Promise<ApiResult<ScheduleForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ScheduleForm>>(route('GetSchedule'), { params: key })),

  /** Updates a schedule or money pledge in place (the record in the query string); a money pledge changed to One Time (Immediate) is charged now. */
  updateSchedule: async (key: ScheduleKey, input: DonationValuesInput): Promise<ApiResult<DonationSaved>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<DonationSaved>>(route('UpdateSchedule'), input, { params: key })),

  /** Stops a schedule: its open instalments dated on or after Stop On are cancelled. */
  stopSchedule: async (input: ScheduleStopInput): Promise<ApiResult<DonationSaved>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<DonationSaved>>(route('StopSchedule'), input)),

  /** My Giving, Single Transaction: `sortBy` `date` / `event` / `organization` / `type` / `status` / `amount`, with the total of the filter. */
  singleGiving: async (query: SingleGivingQuery): Promise<ApiResult<GivingPage<SingleGiving>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GivingPage<SingleGiving>>>(route('GetSingleGiving'), { params: query })),

  /** My Giving, Recurring Transaction (active or inactive schedules with their instalments): `sortBy` `from` / `event` / `until` / `amount` / `frequency`. */
  recurringGiving: async (query: RecurringGivingQuery): Promise<ApiResult<PagedResult<RecurringGiving>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RecurringGiving>>>(route('GetRecurringGiving'), { params: query })),

  /** Failed Donations (the rejected online donations or in-hand checks of the caller): `sortBy` `date` / `event` / `amount`. */
  failedDonations: async (query: FailedDonationQuery): Promise<ApiResult<GivingPage<FailedDonation>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<GivingPage<FailedDonation>>>(route('GetFailedDonations'), { params: query })),

  /** The images of the event of the form (`EventDonor/GetEventDetails`: an event the donor may see). */
  eventImages: async (eventId: number): Promise<ApiResult<DonationEventImages>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationEventImages>>(eventRoute('GetEventDetails'), { params: { eventId } })),

  /** An image of the event (`EventDonor/GetImage`; it needs the bearer token, so an `<img src>` cannot fetch it). */
  eventImage: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(eventRoute('GetImage'), { params: { eventId, imageId }, responseType: 'blob', skipRetry: true }),

  /** The survey the event offers the donor after a donation (`SurveyAnswer/GetForEvent`), or `null` when none (or already answered). */
  donationSurvey: async (eventId: number): Promise<ApiResult<DonationSurvey | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationSurvey | null>>(surveyRoute('GetForEvent'), { params: { eventId } })),

  /** Saves the answered questions of the post-donation survey ("Saved Successfully."). */
  saveDonationSurvey: async (input: DonationSurveyInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(surveyRoute('Save'), input)),

  /** Records the signed return of the MattMoney page (`PaymentAccount/Return`); the final status comes later from MattMoney's signed callback. */
  paymentReturn: async (input: PaymentReturnInput): Promise<ApiResult<PaymentReturnResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PaymentReturnResult>>(accountRoute('Return'), input)),
}
