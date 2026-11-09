import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { mockParishes } from '@mocks/parishes'
import type { Parish, ParishInput, ParishOptions, ParishSummary } from '@app/types/parish'

const route = (action?: string) => apiPath('parish', 'Parish', action)

/**
 * Parish data. Pages and hooks call this service, never `httpClient`. With `VITE_DATA_SOURCE=mock` it answers from `src/mocks`
 * (in the shape and with the texts of the backend); otherwise it calls the Parish service through the gateway. Every method
 * returns an `ApiResult`: the data together with the API's `statusCode` and `statusMessage`, which a toast shows unchanged (rule F-11).
 * The route and field names here are the proposal for the Parish API: align them when the controller exists.
 */
export const parishService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<Parish>>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.list(query) : await httpClient.get<ApiResponse<PagedResult<Parish>>>(route('GetAll'), { params: query })),

  get: async (id: string): Promise<ApiResult<Parish>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.get(id) : await httpClient.get<ApiResponse<Parish>>(route(`GetById/${id}`))),

  create: async (input: ParishInput): Promise<ApiResult<Parish>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.save(input) : await httpClient.post<ApiResponse<Parish>>(route('Create'), input)),

  update: async (id: string, input: ParishInput): Promise<ApiResult<Parish>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.save(input, id) : await httpClient.put<ApiResponse<Parish>>(route(`Update/${id}`), input)),

  remove: async (id: string): Promise<ApiResult<boolean>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.remove(id) : await httpClient.delete<ApiResponse<boolean>>(route(`Delete/${id}`))),

  summary: async (): Promise<ApiResult<ParishSummary>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.summary() : await httpClient.get<ApiResponse<ParishSummary>>(route('GetSummary'))),

  /** The reference lists of the parish form (dioceses, languages, services). */
  options: async (): Promise<ApiResult<ParishOptions>> =>
    unwrapEnvelope(env.useMockApi ? await mockParishes.options() : await httpClient.get<ApiResponse<ParishOptions>>(route('GetOptions'))),
}
