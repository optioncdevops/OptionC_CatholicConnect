import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { RightRole, RightsQuery, RightsTree, SaveRightsInput } from '../types/UserRight.types'

const route = (action: string) => apiPath('parish', 'UserRight', action)

/**
 * User Rights (Parish API, `UserRightController`): the menu rights of a role in the signed-in user's parish. The reads (roles, the feature tree)
 * take their filters in the query string; the save is a JSON body and needs Read/Write on User Rights. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const userRightService = {
  /** The roles the parish can edit (by name, a bounded list): the global roles and the roles the parish added. */
  roles: async (): Promise<ApiResult<RightRole[]>> => unwrapEnvelope(await httpClient.get<ApiResponse<RightRole[]>>(route('GetRightRoles'))),

  /** The whole Parish menu with the effective access of the role (the parish row, else the default of the role, else Deny). */
  rights: async (query: RightsQuery): Promise<ApiResult<RightsTree>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RightsTree>>(route('GetRights'), { params: query })),

  /** Saves the rights in one transaction; the data of the answer is the number of rights inserted or updated. */
  save: async (input: SaveRightsInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('SaveRights'), input)),
}
