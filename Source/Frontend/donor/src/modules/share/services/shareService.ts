import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ShareAccepted, ShareLinkSummary, ShareTokenInput } from '../types/Share.types'

const route = (action: string) => apiPath('donor', 'EventShare', action)

/**
 * The share link landing (Donor API, `EventShareController`): `Resolve` is anonymous and answers only the event and organisation names (one
 * generic message for any link that is not valid); `Accept` needs a Donor session, records the referral and joins the event's organisation.
 * The token travels in the body. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const shareService = {
  resolve: async (input: ShareTokenInput): Promise<ApiResult<ShareLinkSummary>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ShareLinkSummary>>(route('Resolve'), input, { skipAuthRedirect: true })),

  accept: async (input: ShareTokenInput): Promise<ApiResult<ShareAccepted>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ShareAccepted>>(route('Accept'), input)),
}
