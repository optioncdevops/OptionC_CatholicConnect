import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

const route = (action: string) => apiPath('diocese', 'SupportData', action)

/**
 * Data Acquisition (Diocese API, `SupportDataController`): the ten support lists of the Diocese portal. The list is paged, sorted (`name`, and `educationLevel` for
 * Program) and searched on the server (rule F-14); ids and filters travel in the query string, a save is JSON. The diocese is never sent: the API takes it from the
 * token. Six lists are written (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer, Circular Category); the other four are global
 * lists and a write to them is a 403. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const supportDataService = {
  list: async (query: SupportDataQuery): Promise<ApiResult<PagedResult<SupportDataRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SupportDataRow>>>(route('GetSupportData'), { params: query })),

  get: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<SupportDataRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SupportDataRow>>(route('GetSupportDataById'), { params: { supportDataId, id } })),

  /** Adds a row to an editable list of the diocese; the answer's data is the new id (201). */
  create: async (input: SupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSupportData'), input)),

  /** Renames a row of an editable list of the diocese. */
  update: async (input: SupportDataUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSupportData'), input)),

  /** Deletes a row of an editable list of the diocese; the API refuses a global role or system row (403), a row in use (409) and a row of another diocese (404). */
  remove: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSupportData'), { params: { supportDataId, id } })),
}
