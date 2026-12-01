import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CongregationUserCreateInput, CongregationUserListQuery, CongregationUserSummary, CongregationUserUpdateInput } from '../types/CongregationUser.types'

const route = (action: string) => apiPath('parishAcutis', 'CongregationUser', action)

/**
 * The Congregation portal accounts of a congregation (ParishAcutis API, `CongregationUserController`, feature 10): Acutis onboards the Provincials; the
 * list is paged on the server; every write is a JSON body that names the congregation. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const congregationUserService = {
  list: async (query: CongregationUserListQuery): Promise<ApiResult<PagedResult<CongregationUserSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationUserSummary>>>(route('GetUsers'), { params: query })),

  /** Adds a Provincial; the answer's data is the new account id. */
  create: async (congregationId: number, input: CongregationUserCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveUser'), { ...input, congregationId })),

  update: async (congregationId: number, id: number, input: CongregationUserUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateUser'), { ...input, congregationId, id })),

  deactivate: async (congregationId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('DeactivateUser'), { congregationId, id })),

  resetPassword: async (congregationId: number, id: number, newPassword: string, confirmPassword: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ResetUserPassword'), { congregationId, id, newPassword, confirmPassword })),
}
