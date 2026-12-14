import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MyParishProfile } from '../types/MyParishProfile.types'

const route = (action: string) => apiPath('parish', 'MyParishProfile', action)

/**
 * My Parish Profile (Parish API, `MyParishProfileController`, feature 310, script 885): the signed-in member's parish, read only. No identifier is sent;
 * the server takes the parish from the token. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const myParishProfileService = {
  get: async (): Promise<ApiResult<MyParishProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyParishProfile>>(route('GetMyParishProfile'))),
}
