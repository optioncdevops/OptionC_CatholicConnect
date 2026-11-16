import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SessionAnswer } from '../types/Dashboard.types'

/** The calls of the Donor dashboard. Every method returns an `ApiResult` with the API's message (rule F-11). */
export const dashboardService = {
  /** The session read fresh from the database (`Authentication/GetSession`): an account or licence that ended answers 401 and the app signs out. */
  session: async (): Promise<ApiResult<SessionAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SessionAnswer>>(apiPath('donor', 'Authentication', 'GetSession'))),
}
