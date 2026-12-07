import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SignInAnswer } from '@app/types/session'
import type { RightRole, RightRolesQuery, RightsQuery, RightsTree, SaveRightsInput } from '../types/UserRight.types'

const route = (action: string) => apiPath('parishAcutis', 'UserRight', action)

/** What `Authentication/GetSession` answers: the sign-in answer without the token. */
export type SessionAnswer = Omit<SignInAnswer, 'token' | 'expiresAt'>

/**
 * User Rights (ParishAcutis API, `UserRightController`): the menu rights of a role in the Acutis portal and the system rights of a role in the Diocese and Parish portals (common places:
 * one value for every diocese or parish). The reads (roles, the feature tree) take their filters in the query string; the save is a JSON body and needs Read/Write on User Rights.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const userRightService = {
  /** The roles of a portal (by name, a bounded list): the Acutis roles, or the system roles of the Diocese or Parish portal. */
  roles: async (query: RightRolesQuery): Promise<ApiResult<RightRole[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RightRole[]>>(route('GetRightRoles'), { params: query })),

  /** The whole menu of the portal with the effective access of the role (a missing right is Deny). */
  rights: async (query: RightsQuery): Promise<ApiResult<RightsTree>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RightsTree>>(route('GetRights'), { params: query })),

  /** Saves the rights in one transaction; the data of the answer is the number of rights inserted or updated. */
  save: async (input: SaveRightsInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('SaveRights'), input)),

  /** The signed-in user, the role and the menu read fresh from the database (`Authentication/GetSession`), to refresh the session after the rights changed. */
  session: async (): Promise<ApiResult<SessionAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SessionAnswer>>(apiPath('parishAcutis', 'Authentication', 'GetSession'))),
}
