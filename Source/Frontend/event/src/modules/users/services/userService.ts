import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { StaffUser, UserCreateInput, UserPasswordInput, UserQuery, UserRoleOption, UserUpdateInput } from '../types/User.types'

const route = (action: string) => apiPath('event', 'User', action)

/**
 * Users (Event API, `UserController`): the staff of the signed-in user's organisation. The row id travels in the query string and a save is JSON; the organisation and
 * the caller are never sent, and no password comes back. The list is paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const userService = {
  list: async (query: UserQuery): Promise<ApiResult<PagedResult<StaffUser>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffUser>>>(route('GetUsers'), { params: query })),

  /** One user of the organisation (404 for a user of another organisation). */
  get: async (id: number): Promise<ApiResult<StaffUser>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffUser>>(route('GetUserById'), { params: { id } })),

  /** The roles of the organisation for the Role field of the form (`RoleController`; the right needed is the one on the Users page). */
  roles: async (): Promise<ApiResult<UserRoleOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<UserRoleOption[]>>(apiPath('event', 'Role', 'GetRoleOptions'))),

  /** Adds a user (201); the answer's data is the new user id. */
  create: async (input: UserCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveUser'), input)),

  update: async (id: number, input: UserUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateUser'), input, { params: { id } })),

  /** Sets the password of a user; it is encrypted in SQL Server and never returned. */
  setPassword: async (id: number, input: UserPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetUserPassword'), input, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteUser'), { params: { id } })),
}
