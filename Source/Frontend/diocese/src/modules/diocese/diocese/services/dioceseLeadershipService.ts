import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DioceseLeadershipInput, DioceseLeadershipRow } from '../types/Diocese.types'

const route = (action: string) => apiPath('diocese', 'DioceseLeadership', action)

/**
 * The leadership history of the signed-in user's diocese (Diocese API, `DioceseLeadershipController`): the current and past holders of the bishop, bishop's secretary, vicar general
 * and administrator offices. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dioceseLeadershipService = {
  list: async (): Promise<ApiResult<DioceseLeadershipRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseLeadershipRow[]>>(route('GetDioceseLeadership'))),

  save: async (input: DioceseLeadershipInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SaveDioceseLeadership'), input)),

  update: async (input: DioceseLeadershipInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDioceseLeadership'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDioceseLeadership'), { params: { id } })),
}
