import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MissionParish, MissionParishInput, MissionParishOptions, MissionParishQuery, MissionParishSummary } from '../types/MissionParish.types'

const route = (action: string) => apiPath('diocese', 'MissionParish', action)

/**
 * The mission parishes of the signed-in user's diocese (Diocese API, `MissionParishController`): the list is paged, sorted and searched on
 * the server (rule F-14) and can be limited to one parish; ids travel in the query string. Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const missionParishService = {
  list: async (query: MissionParishQuery): Promise<ApiResult<PagedResult<MissionParishSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MissionParishSummary>>>(route('GetMissionParishes'), { params: query })),

  get: async (id: number): Promise<ApiResult<MissionParish>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MissionParish>>(route('GetMissionParish'), { params: { id } })),

  options: async (): Promise<ApiResult<MissionParishOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MissionParishOptions>>(route('GetMissionParishOptions'))),

  /** Adds a mission parish; the answer's data is the new id. */
  create: async (input: MissionParishInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMissionParish'), input)),

  update: async (id: number, input: MissionParishInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMissionParish'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMissionParish'), { params: { id } })),
}
