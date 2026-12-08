import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { InstitutionProfileDetail, InstitutionProfileInput, InstitutionProfileOptions } from '../types/InstitutionProfile.types'

const route = (action: string) => apiPath('institution', 'Institution', action)

/**
 * The Institution Profile page (Institution API, `InstitutionController`, feature 2, IN22): the profile with the owner fields, the country and state lists, the logo as an
 * image and the multipart update of the institution's own fields. The institution is never sent: the API takes it from the token. Every method returns an `ApiResult` with
 * the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const institutionProfileService = {
  get: async (): Promise<ApiResult<InstitutionProfileDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionProfileDetail>>(route('GetInstitutionProfile'))),

  options: async (): Promise<ApiResult<InstitutionProfileOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionProfileOptions>>(route('GetInstitutionOptions'))),

  /** The logo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); an institution without a logo is a 404. */
  logo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetInstitutionLogo'), { responseType: 'blob' }),

  /** Saves the institution's own fields as a multipart form (the logo as a file part). */
  update: async (input: InstitutionProfileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitutionProfile'), toFormData({ ...input }))),
}
