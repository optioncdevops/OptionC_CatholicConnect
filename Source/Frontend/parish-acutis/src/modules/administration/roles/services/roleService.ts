import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { RoleInput, RoleQuery, RoleRow, RoleUpdateInput } from '../types/Role.types'

const route = (action: string) => apiPath('parishAcutis', 'Role', action)

/**
 * Role Details (ParishAcutis API, `RoleController`): the roles of the Acutis portal. The list is paged, sorted (`name`, `type`, `users`) and searched on the
 * server (rule F-14); the id travels in the query string, a save is JSON. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const roleService = {
  list: async (query: RoleQuery): Promise<ApiResult<PagedResult<RoleRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RoleRow>>>(route('GetRoleList'), { params: query })),

  get: async (id: number): Promise<ApiResult<RoleRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RoleRow>>(route('GetRoleById'), { params: { id } })),

  /** Adds a role; the answer's data is the new id (201). */
  create: async (input: RoleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveRole'), input)),

  /** Renames a role; the API refuses a system role. */
  update: async (input: RoleUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateRole'), input)),

  /** Deletes a role with its menu rights; the API refuses a system role and a role that accounts have. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteRole'), { params: { id } })),
}
