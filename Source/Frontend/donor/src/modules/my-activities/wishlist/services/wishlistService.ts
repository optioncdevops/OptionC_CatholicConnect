import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PaymentAccountSetup, WishlistCount, WishlistPage, WishlistPayInput, WishlistPayResult, WishlistQuery, WishlistSaved } from '../types/Wishlist.types'

const route = (action: string) => apiPath('donor', 'Wishlist', action)
const accountRoute = (action: string) => apiPath('donor', 'PaymentAccount', action)

/**
 * My Wishlist of the signed-in donor (Donor API, `WishlistController`, Donor only; the donor is always the token's user, the payment is taken
 * by the server through its payment gateway). The list is paged, sorted and searched on the server (rule F-14). Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const wishlistService = {
  /** One page of the wishlist (`sortBy` `added` / `event` / `organization`) with the caller's joined groups. */
  list: async (query: WishlistQuery): Promise<ApiResult<WishlistPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WishlistPage>>(route('GetList'), { params: query })),

  /** The number of events on the wishlist. */
  count: async (): Promise<ApiResult<WishlistCount>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WishlistCount>>(route('GetCount'))),

  /** Adds an event (the event card's Interested, phase 4); an event already listed answers "Already Added To Wishlist.". */
  add: async (eventId: number): Promise<ApiResult<WishlistSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<WishlistSaved>>(route('Add'), { eventId })),

  /** Removes a row of the wishlist. */
  remove: async (wishlistId: number): Promise<ApiResult<WishlistSaved>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<WishlistSaved>>(route('Remove'), { params: { wishlistId } })),

  /** Pays rows of the wishlist: each is saved as a one-time donation and charged; the answer is the summary per row. */
  pay: async (input: WishlistPayInput): Promise<ApiResult<WishlistPayResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<WishlistPayResult>>(route('Pay'), input)),

  /** Opens the MattMoney page to add or change the donor's saved account (`PaymentAccount/StartSetup`, the organisation must be one of his). */
  startAccountSetup: async (organizationId: number): Promise<ApiResult<PaymentAccountSetup>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PaymentAccountSetup>>(accountRoute('StartSetup'), { organizationId })),
}
