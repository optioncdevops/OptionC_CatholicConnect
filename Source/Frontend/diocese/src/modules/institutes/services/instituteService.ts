import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Institute, InstituteInput } from '../types/Institute.types'

const route = (action: string) => apiPath('diocese', 'Institute', action)

/**
 * The institutes of the signed-in user's diocese (Diocese API, `InstituteController`): the list is paged, sorted and searched on the server
 * (rule F-14), ids travel in the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const instituteService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<Institute>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Institute>>>(route('GetInstitutes'), { params: query })),

  get: async (id: number): Promise<ApiResult<Institute>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Institute>>(route('GetInstitute'), { params: { id } })),

  /** Adds an institute; the answer's data is the new id. */
  create: async (input: InstituteInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInstitute'), input)),

  update: async (id: number, input: InstituteInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitute'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInstitute'), { params: { id } })),
}
