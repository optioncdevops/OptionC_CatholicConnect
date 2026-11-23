import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PortalUser, PortalUserInput, PortalUserQuery, UserHouseOptions } from '../types/User.types'

const route = (controller: string, action: string) => apiPath('congregation', controller, action)

/**
 * The portal users of the congregation (Congregation API, `User`, README 10.2; Provincial only): invite a Local Superior for one house, edit, deactivate and
 * reset the password (the API mails the link). Lists are paged, sorted and searched on the server (rule F-14); every method returns an `ApiResult` (rule F-11).
 */
export const userService = {
  list: async (query: PortalUserQuery): Promise<ApiResult<PagedResult<PortalUser>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PortalUser>>>(route('User', 'GetUsers'), { params: query })),

  get: async (id: number): Promise<ApiResult<PortalUser>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PortalUser>>(route('User', 'GetUser'), { params: { id } })),

  /** Invites a Local Superior of one house; the answer's data is the new user id. */
  create: async (input: PortalUserInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('User', 'SaveUser'), input)),

  update: async (id: number, input: PortalUserInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('User', 'UpdateUser'), { ...input, id })),

  deactivate: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('User', 'DeactivateUser'), { id })),

  /** Sends the user a password reset link. */
  resetPassword: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('User', 'ResetUserPassword'), { id })),

  /** Every house of the scope for the House select (`House/GetHouseOptions` without a presence). */
  houseOptions: async (): Promise<ApiResult<UserHouseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<UserHouseOptions>>(route('House', 'GetHouseOptions'))),
}
