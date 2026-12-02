import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardSummary } from '../types/Dashboard.types'

const route = (action: string) => apiPath('parishAcutis', 'Dashboard', action)

/** The dashboard of the Acutis portal (ParishAcutis API, `DashboardController`; a signed-in user is enough): counts only, never a record. */
export const dashboardService = {
  summary: async (): Promise<ApiResult<DashboardSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardSummary>>(route('GetDashboardSummary'))),
}
