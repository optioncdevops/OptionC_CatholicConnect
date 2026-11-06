import { unwrapEnvelope, type ApiResponse, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { mockParishes } from '@mocks/parishes'
import type { Parish, ParishInput, ParishSummary } from '@app/types/parish'

const route = (action?: string) => apiPath('parish', 'Parish', action)

/**
 * Parish data. Pages and hooks call this service, never `httpClient`. With `VITE_DATA_SOURCE=mock` it answers from `src/mocks`;
 * otherwise it calls the Parish service through the gateway and unwraps the `ResultArgs` envelope. The route and field names
 * here are the proposal for the Parish API: align them when the controller exists.
 */
export const parishService = {
  list: async (query: PageQuery): Promise<PagedResult<Parish>> =>
    env.useMockApi ? mockParishes.list(query) : unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Parish>>>(route('GetAll'), { params: query })),

  get: async (id: string): Promise<Parish> =>
    env.useMockApi ? mockParishes.get(id) : unwrapEnvelope(await httpClient.get<ApiResponse<Parish>>(route(`GetById/${id}`))),

  create: async (input: ParishInput): Promise<Parish> =>
    env.useMockApi ? mockParishes.save(input) : unwrapEnvelope(await httpClient.post<ApiResponse<Parish>>(route('Create'), input)),

  update: async (id: string, input: ParishInput): Promise<Parish> =>
    env.useMockApi ? mockParishes.save(input, id) : unwrapEnvelope(await httpClient.put<ApiResponse<Parish>>(route(`Update/${id}`), input)),

  remove: async (id: string): Promise<void> => {
    if (env.useMockApi) return mockParishes.remove(id)
    await httpClient.delete<ApiResponse<boolean>>(route(`Delete/${id}`))
  },

  summary: async (): Promise<ParishSummary> =>
    env.useMockApi ? mockParishes.summary() : unwrapEnvelope(await httpClient.get<ApiResponse<ParishSummary>>(route('GetSummary'))),
}
