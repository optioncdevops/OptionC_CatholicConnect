import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ParishProfileDetail, ParishProfileOptions, ParishProfileUpdateInput, PastorHistoryQuery, PastorHistoryRow } from '../types/ParishProfile.types'

const route = (action: string) => apiPath('parish', 'ParishProfile', action)

/**
 * The Parish page and its edit form (Parish API, `ParishProfileController`, feature 33): the profile with its clergy and mission parishes, the
 * lists of the form, the logo as an image and the multipart update. The parish is never sent: the API takes it from the token. Every method
 * returns an `ApiResult` with the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const parishProfileService = {
  get: async (): Promise<ApiResult<ParishProfileDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishProfileDetail>>(route('GetParishProfile'))),

  options: async (): Promise<ApiResult<ParishProfileOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishProfileOptions>>(route('GetParishOptions'))),

  /** The logo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a parish without a logo is a 404. */
  logo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetParishLogo'), { responseType: 'blob' }),

  /** One page of the pastor history of the parish (paged, searched and sorted on the server). */
  pastorHistory: async (query: PastorHistoryQuery): Promise<ApiResult<PagedResult<PastorHistoryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PastorHistoryRow>>>(route('GetPastorHistory'), { params: query })),

  /** Saves the profile as a multipart form (the clergy lists as repeated fields, the logo as a file part). */
  update: async (input: ParishProfileUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateParishProfile'), toFormData({ ...input }))),
}
