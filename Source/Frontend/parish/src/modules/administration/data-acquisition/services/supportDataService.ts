import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { StudyLevelOption, SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataRow, SupportDataUpdateInput } from '../types/DataAcquisition.types'

const route = (action: string) => apiPath('parish', 'SupportData', action)

/**
 * Data Acquisition (Parish API, `SupportDataController`): the support lists of the signed-in user's parish. The list is paged, sorted (`name`,
 * `studyLevel`) and searched on the server (rule F-14); ids and filters travel in the query string, a save is JSON. The parish is never sent:
 * the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const supportDataService = {
  list: async (query: SupportDataQuery): Promise<ApiResult<PagedResult<SupportDataRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SupportDataRow>>>(route('GetSupportData'), { params: query })),

  get: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<SupportDataRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SupportDataRow>>(route('GetSupportDataById'), { params: { supportDataId, id } })),

  /** The study levels of the parish by name (a bounded list, no paging): the Study Level select of the Program form and the Program list filter. */
  studyLevelOptions: async (): Promise<ApiResult<StudyLevelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StudyLevelOption[]>>(route('GetStudyLevelOptions'))),

  /** Adds a row; the answer's data is the new id (201). */
  create: async (input: SupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSupportData'), input)),

  /** Renames a row (and, for a program, changes its study level). */
  update: async (input: SupportDataUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSupportData'), input)),

  /** Deletes a row; the API refuses a global role and a row in use. */
  remove: async (supportDataId: SupportDataNodeId, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSupportData'), { params: { supportDataId, id } })),
}
