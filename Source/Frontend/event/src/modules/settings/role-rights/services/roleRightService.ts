import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { RoleRightInput, RoleRightRole, RoleRightRow } from '../types/RoleRight.types'

const route = (action: string) => apiPath('event', 'RoleRight', action)

/**
 * Role rights (Event API, `RoleRightController`): the roles that can be edited, the effective access of one role to every page, and the save of it. The
 * organisation is the signed-in user's and is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const roleRightService = {
  roles: async (): Promise<ApiResult<RoleRightRole[]>> => unwrapEnvelope(await httpClient.get<ApiResponse<RoleRightRole[]>>(route('GetRoleRightRoles'))),

  rights: async (roleId: number): Promise<ApiResult<RoleRightRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RoleRightRow[]>>(route('GetRoleRights'), { params: { roleId } })),

  update: async (input: RoleRightInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateRoleRights'), input)),
}
