import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DailyReading, DailyReadingInput, DailyReadingQuery, DailyReadingRow, DailyReadingUpdateInput } from '../types/DailyReading.types'

const route = (action: string) => apiPath('parish', 'DailyReading', action)

/**
 * Daily readings (Parish API, `DailyReadingController`, feature 63): the parish's own readings. The list is paged, searched and sorted on the server; ids
 * travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const dailyReadingService = {
  list: async (query: DailyReadingQuery): Promise<ApiResult<PagedResult<DailyReadingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DailyReadingRow>>>(route('GetDailyReadings'), { params: query })),

  get: async (id: number): Promise<ApiResult<DailyReading>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DailyReading>>(route('GetDailyReading'), { params: { id } })),

  /** Saves a new reading; the answer's data is the new id (201). */
  create: async (input: DailyReadingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveDailyReading'), input)),

  update: async (input: DailyReadingUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDailyReading'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDailyReading'), { params: { id } })),
}