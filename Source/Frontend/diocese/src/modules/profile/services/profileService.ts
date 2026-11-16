import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ChangePasswordInput, ContactInput, Profile, ProfileOptions } from '../types/Profile.types'

const profileRoute = (action: string) => apiPath('diocese', 'Profile', action)
const authenticationRoute = (action: string) => apiPath('diocese', 'Authentication', action)

/**
 * My Profile (Diocese API, `ProfileController` and `Authentication/ChangePassword`): the signed-in user's own account, contact details, photo and
 * password. The user is never sent: the API takes it from the token. The contact details are JSON, the photo upload is multipart with the one file.
 * Every method returns an `ApiResult` with the API's message (rule F-11), except `photo`, which is the image file itself.
 */
export const profileService = {
  get: async (): Promise<ApiResult<Profile>> => unwrapEnvelope(await httpClient.get<ApiResponse<Profile>>(profileRoute('GetProfile'))),

  /** The countries (with whether they have states) and the states of the Contact Details dialog, in one call. */
  options: async (): Promise<ApiResult<ProfileOptions>> => unwrapEnvelope(await httpClient.get<ApiResponse<ProfileOptions>>(profileRoute('GetProfileOptions'))),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a user without a photo is a 404. */
  photo: async (): Promise<Blob> => await httpClient.get<Blob>(profileRoute('GetPhoto'), { responseType: 'blob' }),

  updateContact: async (input: ContactInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(profileRoute('UpdateContact'), input)),

  /** Uploads the photo (PNG or JPEG, at most 1 MB) as the multipart field `image`; the previous one is replaced. */
  uploadPhoto: async (photo: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(profileRoute('UploadPhoto'), toFormData({ image: photo }))),

  removePhoto: async (): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(profileRoute('RemovePhoto'))),

  /** A wrong current password, or a new one equal to the current one, is a 422 with the API's text. */
  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(authenticationRoute('ChangePassword'), input)),
}
