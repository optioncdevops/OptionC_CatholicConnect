import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import type { ParishDetail, ParishInput, ParishOptions, ParishQuery, ParishSummary } from '@app/types/parish'
import { mockParishes } from '@mocks/parishes'

const route = (action: string) => apiPath('diocese', 'Parish', action)

/**
 * The parishes of the signed-in user's diocese (Diocese API, `ParishController`): the list is paged, sorted and searched on the server
 * (rule F-14) and can be limited to one vicariate; ids travel in the query string. Every method returns an `ApiResult` with the API's
 * message (rule F-11). The administrator password is sent only when typed and is never returned.
 */
export const parishService = {
  list: async (query: ParishQuery): Promise<ApiResult<PagedResult<ParishSummary>>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.list(query) : await httpClient.get<ApiResponse<PagedResult<ParishSummary>>>(route('GetParishes'), { params: query })),

  /** One parish with its mission parishes, administrator login and clergy. */
  get: async (id: number): Promise<ApiResult<ParishDetail>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.get(id) : await httpClient.get<ApiResponse<ParishDetail>>(route('GetParish'), { params: { id } })),

  options: async (): Promise<ApiResult<ParishOptions>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.options() : await httpClient.get<ApiResponse<ParishOptions>>(route('GetParishOptions'))),

  /** Adds a parish with its administrator login and clergy; the answer's data is the new id. */
  create: async (input: ParishInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.create(input) : await httpClient.post<ApiResponse<number>>(route('SaveParish'), input)),

  update: async (id: number, input: ParishInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.update(id, input) : await httpClient.put<ApiResponse<null>>(route('UpdateParish'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.remove(id) : await httpClient.delete<ApiResponse<null>>(route('DeleteParish'), { params: { id } })),
}
