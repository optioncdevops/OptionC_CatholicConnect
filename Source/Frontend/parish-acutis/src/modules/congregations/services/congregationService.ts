import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Congregation, CongregationCountry, CongregationInput, CongregationListQuery, CongregationOptions, CongregationState, CongregationSummary } from '../types/Congregation.types'

const route = (action: string) => apiPath('parishAcutis', 'Congregation', action)
const lookup = (action: string) => apiPath('parishAcutis', 'Lookup', action)

/**
 * The congregation master of the Acutis portal (ParishAcutis API, `CongregationController`, feature 10): the list is paged, sorted and
 * searched on the server (rule F-14), a save is a JSON body, the logo has its own upload and removal. Every method returns an `ApiResult`
 * with the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const congregationService = {
  list: async (query: CongregationListQuery): Promise<ApiResult<PagedResult<CongregationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationSummary>>>(route('GetCongregations'), { params: query })),

  get: async (id: number): Promise<ApiResult<Congregation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Congregation>>(route('GetCongregation'), { params: { id } })),

  /** The live dioceses (home diocese select) and, when a search text is given, the active congregations whose name or abbreviation starts with it. */
  options: async (search?: string, congregationType?: number): Promise<ApiResult<CongregationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationOptions>>(route('GetCongregationOptions'), { params: { search: search || undefined, congregationType, pageSize: 20 } })),

  /** The countries of the generalate and province selects (`Lookup/GetCountries`, any signed-in user). */
  countries: async (): Promise<ApiResult<CongregationCountry[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationCountry[]>>(lookup('GetCountries'))),

  /** The states of one country (`Lookup/GetStates`). */
  states: async (countryId: number): Promise<ApiResult<CongregationState[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationState[]>>(lookup('GetStates'), { params: { countryId } })),

  /** The logo of a congregation as an image (it needs the bearer token, so an `<img src>` cannot fetch it); one without a logo is a 404. */
  logo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetCongregationLogo'), { params: { id }, responseType: 'blob' }),

  /** Adds a congregation; the answer's data is the new id. */
  create: async (input: CongregationInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCongregation'), input)),

  update: async (id: number, input: CongregationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCongregation'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCongregation'), { params: { id } })),

  /** Uploads the logo (multipart); the server chooses the file name and replaces the previous logo. */
  saveLogo: async (id: number, image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveCongregationLogo'), toFormData({ id, image }))),

  removeLogo: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCongregationLogo'), { params: { id } })),
}
