import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult, type PageQuery } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AcutisRoleInput, AcutisRoleRow, AcutisRoleUpdateInput, CountryOption, SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

const route = (action: string) => apiPath('parishAcutis', 'SupportData', action)
const roleRoute = (action: string) => apiPath('parishAcutis', 'Role', action)

/**
 * The Acutis Role tab of Data Acquisition (ParishAcutis API, `RoleController`, the same actions as Role Details): the roles of the Acutis portal. The list is
 * paged, sorted (`name`) and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const acutisRoleService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<AcutisRoleRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AcutisRoleRow>>>(roleRoute('GetRoleList'), { params: query })),

  get: async (id: number): Promise<ApiResult<AcutisRoleRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AcutisRoleRow>>(roleRoute('GetRoleById'), { params: { id } })),

  /** Adds a role; the answer's data is the new id (201). */
  create: async (input: AcutisRoleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(roleRoute('SaveRole'), input)),

  /** Renames a role; the API refuses a system role. */
  update: async (input: AcutisRoleUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(roleRoute('UpdateRole'), input)),

  /** Deletes a role with its menu rights; the API refuses a system role and a role that accounts have. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(roleRoute('DeleteRole'), { params: { id } })),
}

/**
 * Data Acquisition (ParishAcutis API, `SupportDataController`): the roles, countries and states the other portals share. The list is paged,
 * sorted (`name`, `country`) and searched on the server (rule F-14); ids and filters travel in the query string, a save is JSON. Every method
 * returns an `ApiResult` with the API's message (rule F-11).
 */
export const supportDataService = {
  list: async (query: SupportDataQuery): Promise<ApiResult<PagedResult<SupportDataRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SupportDataRow>>>(route('GetSupportData'), { params: query })),

  get: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<SupportDataRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SupportDataRow>>(route('GetSupportDataById'), { params: { supportDataId, id } })),

  /** The active countries by name (about 232, no paging): the Country select of the State form and the State list filter. */
  countryOptions: async (): Promise<ApiResult<CountryOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CountryOption[]>>(route('GetCountryOptions'))),

  /** Adds a row; the answer's data is the new id (201). */
  create: async (input: SupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSupportData'), input)),

  /** Renames a row (and, for a state, changes its country). */
  update: async (input: SupportDataUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSupportData'), input)),

  /** Deletes a row; the API refuses a system role and a row in use. */
  remove: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSupportData'), { params: { supportDataId, id } })),
}
