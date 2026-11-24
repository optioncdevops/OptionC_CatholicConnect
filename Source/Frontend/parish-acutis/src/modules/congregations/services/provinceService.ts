import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Province, ProvinceInput, ProvinceListQuery, ProvinceSummary } from '../types/Congregation.types'

const route = (action: string) => apiPath('parishAcutis', 'CongregationProvince', action)

/**
 * The provinces of a congregation (ParishAcutis API, `CongregationProvinceController`, feature 10): the list is paged on the server, a
 * save is a JSON body. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const provinceService = {
  list: async (query: ProvinceListQuery): Promise<ApiResult<PagedResult<ProvinceSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ProvinceSummary>>>(route('GetProvinces'), { params: query })),

  get: async (id: number): Promise<ApiResult<Province>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Province>>(route('GetProvince'), { params: { id } })),

  /** Adds a province to a congregation; the answer's data is the new id. */
  create: async (congregationId: number, input: ProvinceInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveProvince'), { ...input, congregationId })),

  update: async (id: number, input: ProvinceInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateProvince'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteProvince'), { params: { id } })),
}
