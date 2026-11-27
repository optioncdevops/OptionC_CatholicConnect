import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SignInAnswer } from '@app/types/session'
import type { RightDiocese, RightDiocesesQuery, RightParish, RightParishesQuery, RightRole, RightRolesQuery, RightsQuery, RightsTree, SaveRightsInput } from '../types/UserRight.types'

const route = (action: string) => apiPath('parishAcutis', 'UserRight', action)

/** What `Authentication/GetSession` answers: the sign-in answer without the token. */
export type SessionAnswer = Omit<SignInAnswer, 'token' | 'expiresAt'>

/**
 * User Rights (ParishAcutis API, `UserRightController`): the menu rights of a role in the Acutis, the Diocese or the Parish portal. The reads
 * (roles, dioceses, parishes, the feature tree) take their filters in the query string; the save is a JSON body and needs Read/Write on User
 * Rights. The diocese and parish selectors are paged and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const userRightService = {
  /** The roles of a portal (by name, a bounded list): the five Acutis roles, the roles of the chosen diocese, or the roles of the chosen parish. */
  roles: async (query: RightRolesQuery): Promise<ApiResult<RightRole[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RightRole[]>>(route('GetRightRoles'), { params: query })),

  /** One page of the dioceses for the Diocese portal selector: by name, a prefix search. */
  dioceses: async (query: RightDiocesesQuery): Promise<ApiResult<PagedResult<RightDiocese>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RightDiocese>>>(route('GetRightDioceses'), { params: query })),

  /** One page of the parishes for the Parish portal selector: by name, a prefix search on the name or the code. */
  parishes: async (query: RightParishesQuery): Promise<ApiResult<PagedResult<RightParish>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RightParish>>>(route('GetRightParishes'), { params: query })),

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
