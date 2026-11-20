import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput, ProfileDetails } from '../types/Profile.types'

const route = (action: string) => apiPath('diocese', 'CongregationAuthentication', action)

/**
 * The signed-in congregation user's own profile (Diocese API, `CongregationAuthentication`, README 10.2): the details (read only) and the password change. A wrong
 * current password is refused with the text of the API; `skipAuthRedirect` is not set because the 401 of an ended session must still sign the user out.
 */
export const profileService = {
  details: async (): Promise<ApiResult<ProfileDetails>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ProfileDetails>>(route('GetProfile'))),

  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangePassword'), input)),
}
