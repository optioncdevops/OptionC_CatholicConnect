import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CandleInput, JournalEntry, JournalEntryInput, JournalQuery, TodayData } from '../types/Today.types'

const route = (controller: string, action: string) => apiPath('parish', controller, action)

/**
 * The Today tab of a member (Parish API, `TodayController`, `CandleController`, `JournalController`): the day banner data, lighting a candle and the prayer journal.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const todayService = {
  /** The data of today: liturgical day, candles, the member's novena and the prayer of the day. */
  getToday: async (): Promise<ApiResult<TodayData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TodayData>>(route('Today', 'GetToday'))),

  /** Lights a candle for 24 hours; the API refuses a second one while one burns. */
  lightCandle: async (input: CandleInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('Candle', 'LightCandle'), input)),

  /** One page of the member's journal entries, newest first. */
  listJournal: async (query: JournalQuery): Promise<ApiResult<PagedResult<JournalEntry>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JournalEntry>>>(route('Journal', 'GetJournalEntries'), { params: query })),

  /** Saves a journal entry. */
  saveJournalEntry: async (input: JournalEntryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('Journal', 'SaveJournalEntry'), input)),

  /** Deletes a journal entry. */
  deleteJournalEntry: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('Journal', 'DeleteJournalEntry'), { params: { id } })),
}
