import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MissionParish, MissionParishInput, MissionParishOptions, MissionParishQuery, MissionParishRow, MissionParishUpdateInput } from '../types/MissionParish.types'

const route = (action: string) => apiPath('parish', 'MissionParish', action)

/**
 * Mission Parishes (Parish API, `MissionParishController`, feature 34): the mission parishes of the signed-in user's parish. The list is paged,
 * searched and sorted on the server; ids travel in the query string; the bodies are JSON. The main parish is never sent: the API takes it from
 * the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const missionParishService = {
  list: async (query: MissionParishQuery): Promise<ApiResult<PagedResult<MissionParishRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MissionParishRow>>>(route('GetMissionParishes'), { params: query })),

  get: async (id: number): Promise<ApiResult<MissionParish>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MissionParish>>(route('GetMissionParish'), { params: { id } })),

  options: async (): Promise<ApiResult<MissionParishOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MissionParishOptions>>(route('GetMissionParishOptions'))),

  /** The answer's data is the new id (201). */
  create: async (input: MissionParishInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMissionParish'), input)),

  update: async (input: MissionParishUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMissionParish'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMissionParish'), { params: { id } })),
}
