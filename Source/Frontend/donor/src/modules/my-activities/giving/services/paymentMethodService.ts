import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PaymentMethod, PaymentMethodAddInput, PaymentMethodAdded } from '../types/PaymentMethod.types'

const route = (action: string) => apiPath('donor', 'PaymentMethod', action)

/**
 * My Payment Methods of the signed-in donor (Donor API, `PaymentMethodController`, Donor only; the donor is always the token's user). The
 * card and bank details of Add are sent once in the body and tokenised by the API with MattMoney; nothing of them is kept here. The list is
 * small and bounded (a donor's saved methods of one organisation) and is returned whole. Every method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const paymentMethodService = {
  /** The donor's saved methods of the organisation, Primary first. */
  list: async (organizationId: number): Promise<ApiResult<PaymentMethod[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PaymentMethod[]>>(route('List'), { params: { organizationId } })),

  /** Saves a new card or bank account (201); a refusal of MattMoney answers 422 with its `failedReason`. */
  add: async (input: PaymentMethodAddInput): Promise<ApiResult<PaymentMethodAdded>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PaymentMethodAdded>>(route('Add'), input, { skipRetry: true })),

  /** Makes a method the Primary one (the one schedules and wishlist payments are charged to). */
  setPrimary: async (paymentMethodId: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(route('SetPrimary'), { paymentMethodId })),

  /** Deletes a method (the Primary one is refused with 422). */
  remove: async (paymentMethodId: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<unknown>>(route('Delete'), { params: { paymentMethodId } })),
}
