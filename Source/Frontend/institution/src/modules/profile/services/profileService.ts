import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangePasswordInput, ProfileDetails, ProfileInput } from '../types/Profile.types'

/**
 * The signed-in user's own account (Institution API, IN20): My Profile (`Profile/GetProfile`, `Profile/UpdateProfile`, feature 7) and Change Password
 * (`Authentication/ChangePassword`, feature 8). `skipAuthRedirect` is not set: the 401 of an ended session must still sign the user out.
 */
export const profileService = {
  /** The details of the signed-in user in the institution of the session. */
  details: async (): Promise<ApiResult<ProfileDetails>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ProfileDetails>>(apiPath('institution', 'Profile', 'GetProfile'))),

  /** Saves the first and last name; the e-mail cannot be changed here. */
  update: async (input: ProfileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(apiPath('institution', 'Profile', 'UpdateProfile'), input)),

  /** Changes the password; a wrong current password is refused with the text of the API. */
  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(apiPath('institution', 'Authentication', 'ChangePassword'), input)),
}
