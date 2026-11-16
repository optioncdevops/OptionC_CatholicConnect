import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult, type PageQuery } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CountryRow, StateQuery, StateRow, SupportDataDetail, SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/SupportData.types'

const route = (action: string) => apiPath('event', 'SupportData', action)

/**
 * Support data (Event API, `SupportDataController`): the eight editable lists of the signed-in user's parish and the read-only countries and
 * states. Lists are paged, sorted and searched on the server (rule F-14); ids and filters travel in the query string, a save is JSON. The parish
 * is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const supportDataService = {
  list: async (query: SupportDataQuery): Promise<ApiResult<PagedResult<SupportDataRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SupportDataRow>>>(route('GetSupportData'), { params: query })),

  get: async (nodeId: SupportDataNodeId, id: number): Promise<ApiResult<SupportDataDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SupportDataDetail>>(route('GetSupportDataById'), { params: { nodeId, id } })),

  /** Adds a row (201). */
  create: async (input: SupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSupportData'), input)),

  /** Renames a row; the id is in the query string, the body is the node and the name. */
  update: async ({ id, ...body }: SupportDataUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSupportData'), body, { params: { id } })),

  /** Deletes a row; the API refuses a row in use (409). */
  remove: async (nodeId: SupportDataNodeId, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSupportData'), { params: { nodeId, id } })),

  /** One page of the global countries (read only). */
  countries: async (query: PageQuery): Promise<ApiResult<PagedResult<CountryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CountryRow>>>(route('GetCountries'), { params: query })),

  /** One page of the global states, optionally of one country (read only). */
  states: async (query: StateQuery): Promise<ApiResult<PagedResult<StateRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StateRow>>>(route('GetStates'), { params: query })),
}
