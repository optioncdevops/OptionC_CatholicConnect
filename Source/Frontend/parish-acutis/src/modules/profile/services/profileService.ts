import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput, SessionAnswer } from '../types/Profile.types'

const route = (action: string) => apiPath('parishAcutis', 'Authentication', action)

/**
 * The signed-in user's own profile (ParishAcutis API, `AuthenticationController`): the session (user and roles, read-only) and the
 * password change. A wrong current password, or a new one equal to the current one, is a 422 with the API's text; `skipAuthRedirect` is not set because the 401 of an ended
 * session must still sign the user out.
 */
export const profileService = {
  session: async (): Promise<ApiResult<SessionAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SessionAnswer>>(route('GetSession'))),

  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangePassword'), input)),
}
