import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SupportMessageInput } from '../types/Support.types'

/** The legacy secure-message route through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/SecureMessage/{Action}`). */
const route = (action: string) => apiPath('diocese', 'Legacy/SecureMessage', action)

/**
 * The Support page's call to the legacy school system (menu feature 57). The Diocese API adds the diocese and the legacy user from the
 * token; the page sends only what the person wrote. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const supportService = {
  /** Sends a message to OptionC support (legacy `SecureMessage/SendMessage`; nothing is stored). */
  send: async (input: SupportMessageInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SendMessage'), input)),
}
