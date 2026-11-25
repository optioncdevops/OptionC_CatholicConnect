import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { OrganizationRole, RoleInput, RoleQuery } from '../types/Role.types'

const route = (action: string) => apiPath('event', 'Role', action)

/**
 * Roles (Event API, `RoleController`): the roles of the signed-in user's organisation. The row id travels in the query string and a save is JSON; the organisation and the
 * caller are never sent. The list is paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const roleService = {
  list: async (query: RoleQuery): Promise<ApiResult<PagedResult<OrganizationRole>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationRole>>>(route('GetRoles'), { params: query })),

  /** Adds a role (201); the answer's data is the new role id. */
  create: async (input: RoleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveRole'), input)),

  /** Renames a role (403 for the built-in role). */
  update: async (id: number, input: RoleInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateRole'), input, { params: { id } })),

  /** Deletes a role (409 while staff hold it, 403 for the built-in role). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteRole'), { params: { id } })),
}
