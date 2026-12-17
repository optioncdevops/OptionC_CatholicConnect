import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { DioceseSettingDetail, DioceseSettingInput, DioceseTimeZone, DioceseTimeZoneInput } from '../types/GeneralSetting.types'

const route = (action: string) => apiPath('diocese', 'DioceseSetting', action)

/**
 * General Settings (Diocese API, `DioceseSettingController`): the id prefixes, the Google Calendar fields, the logo, the digital signature and the banners of
 * the signed-in user's diocese. The settings are JSON; an image upload is multipart with the one file; ids travel in the query string. The diocese is
 * never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11), except `banner`, `logo` and
 * `signature`, which are the image files themselves.
 */
export const dioceseSettingService = {
  get: async (): Promise<ApiResult<DioceseSettingDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseSettingDetail>>(route('GetSetting'))),

  save: async (input: DioceseSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveSetting'), input)),

  /** The time zone of the diocese; the id is null while none is configured. */
  timeZone: async (): Promise<ApiResult<DioceseTimeZone>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseTimeZone>>(route('GetTimeZone'))),

  /** Sets the time zone of the diocese (one of the seven USA zones; needs Read/Write). */
  saveTimeZone: async (input: DioceseTimeZoneInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveTimeZone'), input)),

  /** A banner as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a banner of another diocese is a 404. */
  banner: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetBanner'), { params: { id }, responseType: 'blob' }),

  /** Uploads one banner (PNG or JPEG, at most 2 MB); the answer's data is the new banner id (201). */
  uploadBanner: async (image: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBanner'), toFormData({ image }))),

  removeBanner: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBanner'), { params: { id } })),

  /** The diocese logo as an image; a diocese without a logo is a 404. */
  logo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLogo'), { responseType: 'blob' }),

  /** Uploads the logo (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadLogo: async (image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveLogo'), toFormData({ image }))),

  /** Removes the logo and its file (needs Read/Write); a diocese without a logo is a 404. */
  removeLogo: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteLogo'))),

  /** The digital signature as an image; a diocese without one is a 404. */
  signature: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetSignature'), { responseType: 'blob' }),

  /** Uploads the digital signature (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadSignature: async (image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveSignature'), toFormData({ image }))),

  /** Removes the digital signature and its file (needs Read/Write); a diocese without one is a 404. */
  removeSignature: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSignature'))),
}
