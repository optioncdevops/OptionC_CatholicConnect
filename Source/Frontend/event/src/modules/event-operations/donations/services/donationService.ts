import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DonationEventPick, DonationEventPickQuery, DonationForm, DonationInput, DonationPage, DonationQuery, PledgePage } from '../types/Donation.types'

const route = (action: string) => apiPath('event', 'Donation', action)

/**
 * Donations (Event API, `DonationController`): the donations of one event of the signed-in user's parish. The event and the row id travel in the
 * query string, a save is JSON; the parish and the user are never sent. The list is paged, sorted and searched on the server (rule F-14). Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const donationService = {
  list: async (query: DonationQuery): Promise<ApiResult<DonationPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationPage>>(route('GetDonations'), { params: query })),

  /** The donation form: the header, the donation (`id` 0 gives the blank form, no donation) and the payment types. */
  get: async (eventId: number, id: number): Promise<ApiResult<DonationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationForm>>(route('GetDonationById'), { params: { eventId, id } })),

  /** Adds a donation (201); the answer's data is the new donation id. */
  create: async (eventId: number, input: DonationInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveDonation'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: DonationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDonation'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDonation'), { params: { eventId, id } })),

  /** One page of the pledges visitors made to the event on the public page, with the pledged total; the query is the one of the donation list (`date`, `name`, `amount`). */
  pledges: async (query: DonationQuery): Promise<ApiResult<PledgePage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgePage>>(route('GetPledges'), { params: query })),

  /** Deletes a pledge. */
  removePledge: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePledge'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: DonationEventPickQuery): Promise<ApiResult<PagedResult<DonationEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonationEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
