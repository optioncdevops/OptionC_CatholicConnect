import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SeminaryCreateInput, SeminaryDetail, SeminaryInput, SeminaryListRow, SeminaryOptions } from '../types/Seminary.types'

const route = (action: string) => apiPath('congregation', 'Seminary', action)

/**
 * The seminaries of the signed-in Provincial's congregation (Congregation API, `SeminaryController`; Seminary Portal owner side, the Provincial only): the list is paged, sorted and searched on the server
 * (rule F-14), ids travel in the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const seminaryService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<SeminaryListRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SeminaryListRow>>>(route('GetSeminaries'), { params: query })),

  get: async (id: number): Promise<ApiResult<SeminaryDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryDetail>>(route('GetSeminary'), { params: { id } })),

  /** The dioceses, states and countries of the form. */
  options: async (): Promise<ApiResult<SeminaryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryOptions>>(route('GetSeminaryOptions'))),

  /** Adds a seminary with its first Seminary Portal Administrator; the answer's data is the new id. */
  create: async (input: SeminaryCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSeminary'), input)),

  update: async (id: number, input: SeminaryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSeminary'), { ...input, id })),

  /** Activates or deactivates a seminary (a seminary is never deleted). */
  setStatus: async (id: number, isActive: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetSeminaryStatus'), { id, isActive })),
}
