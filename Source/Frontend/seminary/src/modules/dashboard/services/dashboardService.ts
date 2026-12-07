import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Dashboard } from '../types/Dashboard.types'

const route = (action: string) => apiPath('seminary', 'Dashboard', action)

/** Dashboard (`DashboardController`): the figures, charts, staff, tasks and recent activity of the entered seminary. */
export const dashboardService = {
  get: async (): Promise<ApiResult<Dashboard>> => unwrapEnvelope(await httpClient.get<ApiResponse<Dashboard>>(route('GetDashboard'))),
}
