import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput, ProfileDetails } from '../types/Profile.types'

const route = (action: string) => apiPath('parishAcutis', 'Authentication', action)

/**
 * The signed-in user's own profile (ParishAcutis API, `AuthenticationController`): the details (read-only) and the
 * password change. A wrong current password, or a new one equal to the current one, is a 422 with the API's text; `skipAuthRedirect` is not set because the 401 of an ended
 * session must still sign the user out.
 */
export const profileService = {
  /** The user's own details (name, role, contact data, whether a photo exists). */
  details: async (): Promise<ApiResult<ProfileDetails>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ProfileDetails>>(route('GetProfile'))),

  /** The user's own photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a user without a photo is a 404. */
  photo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetMyPhoto'), { responseType: 'blob' }),

  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangePassword'), input)),
}
