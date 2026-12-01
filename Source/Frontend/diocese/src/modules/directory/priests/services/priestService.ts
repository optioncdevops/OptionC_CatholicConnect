import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { PriestDetail, PriestInput, PriestOptions, PriestQuery, PriestSummary } from '../types/Priest.types'

const route = (action: string) => apiPath('diocese', 'Priest', action)

/**
 * The pastors of the signed-in user's diocese (Diocese API, `PriestController`): the list is paged, sorted and searched on the server (rule F-14); ids travel in the query
 * string; the photo and the signature are images the API serves with the bearer token and accepts as a multipart upload. Every method returns an `ApiResult` with the API's
 * message (rule F-11). The password is sent only when typed and is never returned.
 */
export const priestService = {
  list: async (query: PriestQuery): Promise<ApiResult<PagedResult<PriestSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PriestSummary>>>(route('GetPriests'), { params: query })),

  /** One pastor with the sacraments, education, formation and history. */
  get: async (id: number): Promise<ApiResult<PriestDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PriestDetail>>(route('GetPriest'), { params: { id } })),

  options: async (): Promise<ApiResult<PriestOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PriestOptions>>(route('GetPriestOptions'))),

  /** Adds a pastor with the account, profile and tab lists; the answer's data is the new id. */
  create: async (input: PriestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SavePriest'), input)),

  update: async (id: number, input: PriestInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdatePriest'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePriest'), { params: { id } })),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a pastor without one is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetPriestPhoto'), { params: { id }, responseType: 'blob' }),

  /** Uploads the photo (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadPhoto: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SavePriestPhoto'), toFormData({ id, image }))),

  removePhoto: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePriestPhoto'), { params: { id } })),

  /** The signature as an image; a pastor without one is a 404. */
  signature: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetPriestSignature'), { params: { id }, responseType: 'blob' }),

  /** Uploads the signature (PNG or JPEG, at most 1 MB); it replaces the current one. */
  uploadSignature: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SavePriestSignature'), toFormData({ id, image }))),

  removeSignature: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePriestSignature'), { params: { id } })),
}
