import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ParishCongregationDetail, ParishCongregationQuery, ParishCongregationRow, ReligiousServingRow } from '../types/ReligiousCongregation.types'

const route = (action: string) => apiPath('parish', 'ParishCongregation', action)

/**
 * Religious Congregations (Parish API, `ParishCongregationController`, feature 113, decision RC12): read only. The parish and the diocese are the token's and never sent; the
 * lists are paged, searched and sorted on the server. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const religiousCongregationService = {
  congregations: async (query: ParishCongregationQuery): Promise<ApiResult<PagedResult<ParishCongregationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishCongregationRow>>>(route('GetCongregations'), { params: query })),

  serving: async (query: ParishCongregationQuery): Promise<ApiResult<PagedResult<ReligiousServingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ReligiousServingRow>>>(route('GetReligiousServing'), { params: query })),

  /** One related congregation with its houses and works in the parish; a congregation not related to the parish is a 404. */
  congregation: async (id: number): Promise<ApiResult<ParishCongregationDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishCongregationDetail>>(route('GetCongregation'), { params: { id } })),
}
