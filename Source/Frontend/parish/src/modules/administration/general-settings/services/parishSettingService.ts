import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ParishSettingDetail, ParishSettingInput } from '../types/GeneralSetting.types'

const route = (action: string) => apiPath('parish', 'ParishSetting', action)

/**
 * General Settings (Parish API, `ParishSettingController`): the prefixes, the registration switch and the banners of the signed-in user's parish.
 * The settings are JSON; a banner upload is multipart with the one file; ids travel in the query string. The parish is never sent: the API takes
 * it from the token. Every method returns an `ApiResult` with the API's message (rule F-11), except `banner`, which is the image file itself.
 */
export const parishSettingService = {
  get: async (): Promise<ApiResult<ParishSettingDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishSettingDetail>>(route('GetSetting'))),

  save: async (input: ParishSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveSetting'), input)),

  /** A banner as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a banner of another parish is a 404. */
  banner: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetBanner'), { params: { id }, responseType: 'blob' }),

  /** Uploads one banner (PNG or JPEG, at most 2 MB); the answer's data is the new banner id (201). */
  uploadBanner: async (image: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBanner'), toFormData({ image }))),

  removeBanner: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBanner'), { params: { id } })),
}
