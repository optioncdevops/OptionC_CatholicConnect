import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CalendarEntry } from '../types/EventsCalendar.types'

/**
 * Events calendar (Event API, `DashboardController`): the events of the signed-in user's parish that overlap a window of dates (at most 62 days). The parish is the
 * signed-in user's; only the window is sent.
 */
export const eventsCalendarService = {
  entries: async (startDate: string, endDate: string): Promise<ApiResult<CalendarEntry[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CalendarEntry[]>>(apiPath('event', 'Dashboard', 'GetCalendar'), { params: { startDate, endDate } })),
}
