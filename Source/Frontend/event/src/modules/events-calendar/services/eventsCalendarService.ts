import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CalendarEntry, CalendarEventDetail } from '../types/EventsCalendar.types'

/**
 * Events calendar (Event API, `DashboardController`): the events of the signed-in user's parish that overlap a window of dates (at most 62 days). The parish is the
 * signed-in user's; only the window is sent. The details card of an event reads its description and cover image on demand (`Event/GetEventById`, `EventFile/GetEventImage`).
 */
export const eventsCalendarService = {
  entries: async (startDate: string, endDate: string): Promise<ApiResult<CalendarEntry[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CalendarEntry[]>>(apiPath('event', 'Dashboard', 'GetCalendar'), { params: { startDate, endDate } })),

  /** The description and the cover images of one event, for its details card. */
  detail: async (eventId: number): Promise<ApiResult<CalendarEventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CalendarEventDetail>>(apiPath('event', 'Event', 'GetEventById'), { params: { id: eventId } })),

  /** A cover image of an event as an image file (it needs the bearer token, so it is fetched as a blob). */
  coverImage: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('event', 'EventFile', 'GetEventImage'), { params: { eventId, imageId }, responseType: 'blob' }),

  /** The organizer logo of an event as an image file (the card shows it when the event has no cover image). */
  logoImage: async (eventId: number): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('event', 'EventFile', 'GetOrganizerLogo'), { params: { eventId }, responseType: 'blob' }),
}
