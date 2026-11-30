import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { LiturgyReading } from '../types/LiturgyCalendar.types'

/**
 * Liturgy calendar (Parish API, `LiturgyCalendarController`, feature 58): the readings of the Acutis portal between two days (`yyyy-MM-dd`, at most 62 days),
 * read only. Returns an `ApiResult` with the API's message (rule F-11).
 */
export const liturgyCalendarService = {
  readings: async (fromDate: string, toDate: string): Promise<ApiResult<LiturgyReading[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiturgyReading[]>>(apiPath('parish', 'LiturgyCalendar', 'GetLiturgyCalendar'), { params: { fromDate, toDate } })),
}