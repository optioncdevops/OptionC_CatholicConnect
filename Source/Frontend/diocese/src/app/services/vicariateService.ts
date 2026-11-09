import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import type { Vicariate, VicariateInput, VicariateOptions, VicariateSummary } from '@app/types/vicariate'
import { mockVicariates } from '@mocks/vicariates'

const route = (action: string) => apiPath('diocese', 'Vicariate', action)

/**
 * The vicariates of the signed-in user's diocese (Diocese API, `VicariateController`): the list is paged, sorted and searched on the server
 * (rule F-14), ids travel in the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const vicariateService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<VicariateSummary>>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.list(query) : await httpClient.get<ApiResponse<PagedResult<VicariateSummary>>>(route('GetVicariates'), { params: query })),

  get: async (id: number): Promise<ApiResult<Vicariate>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.get(id) : await httpClient.get<ApiResponse<Vicariate>>(route('GetVicariate'), { params: { id } })),

  options: async (): Promise<ApiResult<VicariateOptions>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.options() : await httpClient.get<ApiResponse<VicariateOptions>>(route('GetVicariateOptions'))),

  /** Adds a vicariate; the answer's data is the new id. */
  create: async (input: VicariateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.create(input) : await httpClient.post<ApiResponse<number>>(route('SaveVicariate'), input)),

  update: async (id: number, input: VicariateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.update(id, input) : await httpClient.put<ApiResponse<null>>(route('UpdateVicariate'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(env.useMockApi ? await mockVicariates.remove(id) : await httpClient.delete<ApiResponse<null>>(route('DeleteVicariate'), { params: { id } })),
}
