import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyBulkUpdateInput, FamilyDetail, FamilyHousehold, FamilyInput, FamilyOptions, FamilyQuery, FamilyRow, FamilyUpdateInput } from '../types/Family.types'

const route = (action: string) => apiPath('parish', 'Family', action)

/**
 * Families (Parish API, `FamilyController`, feature 5): the families of the signed-in user's parish with their members. The list is paged,
 * searched and sorted on the server; ids travel in the query string; the bodies are JSON. The parish is never sent: the API takes it from
 * the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyService = {
  list: async (query: FamilyQuery): Promise<ApiResult<PagedResult<FamilyRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyRow>>>(route('GetFamilies'), { params: query })),

  get: async (id: number): Promise<ApiResult<FamilyDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyDetail>>(route('GetFamily'), { params: { id } })),

  options: async (): Promise<ApiResult<FamilyOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyOptions>>(route('GetFamilyOptions'))),

  /** One page of the active households of the parish (searched in the code and name, sorted by name): the household picker of the Add Family form. */
  households: async (query: PageQuery): Promise<ApiResult<PagedResult<FamilyHousehold>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyHousehold>>>(route('GetFamilyHouseholds'), { params: query })),

  /** The answer's data is the new id (201). */
  create: async (input: FamilyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveFamily'), input)),

  update: async (input: FamilyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateFamily'), input)),

  /** The answer's data is the number of families changed. */
  bulkUpdate: async (input: FamilyBulkUpdateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('BulkUpdateFamilies'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFamily'), { params: { id } })),
}
