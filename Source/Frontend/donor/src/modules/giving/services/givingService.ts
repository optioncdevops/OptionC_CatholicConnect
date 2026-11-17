import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DonationForm, DonationInput, DonationSaved, DonationTarget } from '../types/Giving.types'

const route = (action: string) => apiPath('donor', 'Giving', action)

/**
 * Make Donation of the signed-in donor (Donor API, `GivingController`, Donor only; the donor is always the token's user, the payment is taken
 * by the server through its payment gateway). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const givingService = {
  /** The form of an event (`eventId`) or an organisation (`organizationId`): header, Pay enabled, joined groups, categories. */
  form: async (target: DonationTarget): Promise<ApiResult<DonationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonationForm>>(route('GetDonationForm'), { params: target })),

  /** Saves a one-time donation (charged at once) or a scheduled / recurring donation (instalments Pending). */
  save: async (input: DonationInput): Promise<ApiResult<DonationSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<DonationSaved>>(route('SaveDonation'), input)),
}
