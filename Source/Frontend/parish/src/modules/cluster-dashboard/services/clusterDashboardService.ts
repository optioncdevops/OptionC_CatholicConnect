import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toLoginResult, type LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { ClusterDashboard, ClusterDashboardQuery } from '../types/ClusterDashboard.types'

const route = (action: string) => apiPath('parish', 'ClusterDashboard', action)

/** The Cluster Dashboard (feature 129) and the switch between the parishes of the cluster (`Authentication/SwitchParish`). */
export const clusterDashboardService = {
  /** The cluster, its parishes, the figures of the selected parishes for the period with their totals, the upcoming events and the open approvals. */
  get: async (query: ClusterDashboardQuery): Promise<ApiResult<ClusterDashboard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ClusterDashboard>>(route('GetClusterDashboard'), { params: query })),

  /** A new session in another parish of the cluster (the API checks the parish and keeps the role and its rights). */
  switchParish: async (parishId: number): Promise<ApiResult<LoginResult>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(apiPath('parish', 'Authentication', 'SwitchParish'), { parishId }))
    return { ...result, data: toLoginResult(result.data) }
  },
}
