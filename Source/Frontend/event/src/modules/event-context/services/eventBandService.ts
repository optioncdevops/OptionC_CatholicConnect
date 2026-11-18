import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'

/** What the event header shows: the name, the schedule in the event's own time zone (`yyyy-MM-dd`, `HH:mm`), the location and the status (`Event/GetEventById`). */
export interface EventBandData {
  name: string
  /** The description of the event (the share preview of Marketing shows it). */
  description: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  timeZoneId: string
  locationName: string
  statusName: string
  isCompleted: boolean
}

/** The one call of the event header: the event of an event page. The parish and the user are never sent: the API takes them from the token. */
export const eventBandService = {
  get: async (eventId: number): Promise<ApiResult<EventBandData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventBandData>>(apiPath('event', 'Event', 'GetEventById'), { params: { id: eventId } })),
}
