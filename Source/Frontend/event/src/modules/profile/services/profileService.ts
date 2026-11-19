import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput } from '../types/Profile.types'

const authenticationRoute = (action: string) => apiPath('event', 'Authentication', action)

/**
 * My Profile (Event API, `Authentication/ChangePassword`): the signed-in user changes their own password. The user is never sent: the API takes it from the token.
 * A wrong current password, or a new one equal to the current one, is a 422 with the API's text.
 */
export const profileService = {
  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(authenticationRoute('ChangePassword'), input)),
}
