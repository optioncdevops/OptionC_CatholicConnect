import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SignInAnswer } from '@app/types/session'
import type { ChangePasswordInput } from '../types/Profile.types'

const authenticationRoute = (action: string) => apiPath('event', 'Authentication', action)

/**
 * My Profile (Event API, `Authentication/ChangePassword`): the signed-in user changes their own password. The user is never sent: the API takes it from the token.
 * A wrong current password, or a new one equal to the current one, is a 422 with the API's text. A change ends the other sessions of the user (QA D71), so the answer carries a fresh session and token that replace the old token.
 */
export const profileService = {
  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<SignInAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer | null>>(authenticationRoute('ChangePassword'), input)),
}
