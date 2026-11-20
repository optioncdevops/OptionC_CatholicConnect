import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PortalDashboard } from '../types/Dashboard.types'

/** The dashboard of the Congregation portal (Diocese API, `PortalDashboard`, README 10.2): the counts of the token's scope. */
export const dashboardService = {
  get: async (): Promise<ApiResult<PortalDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PortalDashboard>>(apiPath('diocese', 'PortalDashboard', 'GetDashboard'))),
}
