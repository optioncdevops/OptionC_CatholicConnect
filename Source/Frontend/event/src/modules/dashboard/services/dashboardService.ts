import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardData } from '../types/Dashboard.types'

const route = (action: string) => apiPath('event', 'Dashboard', action)

/**
 * Dashboard (Event API, `DashboardController`): every figure of the Dashboard page in one call. The parish is the signed-in user's; nothing is sent. The answer carries
 * the API's message (rule F-11).
 */
export const dashboardService = {
  get: async (): Promise<ApiResult<DashboardData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardData>>(route('GetDashboard'))),
}
