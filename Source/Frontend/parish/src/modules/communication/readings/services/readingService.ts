import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ReadingPlan, ReadingPlanItemInput, TodayReadings } from '../types/Reading.types'

const route = (action: string) => apiPath('parish', 'Reading', action)
const planRoute = (action: string) => apiPath('parish', 'ReadingPlan', action)

/**
 * The Bible Readings of a member (Parish API, `ReadingController` and `ReadingPlanController`): the readings of the Mass of today, the active reading plan and
 * ticking a passage of it. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const readingService = {
  /** The readings of the Mass of today with the address of the full list. */
  getToday: async (): Promise<ApiResult<TodayReadings>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TodayReadings>>(route('GetTodayReadings'))),

  /** The readings of a day with their full text; an empty date means today. */
  getByDate: async (date: string): Promise<ApiResult<TodayReadings>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TodayReadings>>(route('GetReadings'), { params: date === '' ? undefined : { date } })),

  /** Every reading plan that runs today with the member's progress (the parish's first, oldest first). */
  getPlan: async (): Promise<ApiResult<ReadingPlan[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReadingPlan[]>>(planRoute('GetReadingPlan'))),

  /** Toggles one passage of the plan between read and unread. */
  checkPlanItem: async (input: ReadingPlanItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(planRoute('CheckPlanItem'), input)),
}
