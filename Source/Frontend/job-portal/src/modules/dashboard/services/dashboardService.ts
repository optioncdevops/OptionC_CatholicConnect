import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardAccount } from '../types/Dashboard.types'

/** The data of the Job Portal dashboard (Job Portal API). For now only the signed-in account, whose role and place the dashboard shows. */
export const dashboardService = {
  /** The account of the stored token (`Authentication/GetSession`). */
  account: async (): Promise<ApiResult<DashboardAccount>> => unwrapEnvelope(await httpClient.get<ApiResponse<DashboardAccount>>(apiPath('jobPortal', 'Authentication', 'GetSession'))),
}
