import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Parish360 } from '../types/Parish360.types'

const route = (action: string) => apiPath('parish', 'Parish360', action)

/**
 * Parish 360 View (Parish API, `Parish360Controller`, feature 111, owner decision O5): the read-only summary of the signed-in parish. The parish is never
 * sent; the server sends names only for the sections the role may read. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const parish360Service = {
  get: async (): Promise<ApiResult<Parish360>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Parish360>>(route('GetParish360'))),
}
