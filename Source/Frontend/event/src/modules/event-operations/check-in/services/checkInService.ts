import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CheckInAttendee, CheckInCodeInput, CheckInPage, CheckInQuery } from '../types/CheckIn.types'

const route = (action: string) => apiPath('event', 'CheckIn', action)

/**
 * Check-In (Event API, `CheckInController`): the attendees of one event of the signed-in user's parish. The event and the row ids travel in the
 * query string; the scan box sends only the typed code. The list is paged, sorted and searched on the server (rule F-14). Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const checkInService = {
  list: async (query: CheckInQuery): Promise<ApiResult<CheckInPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CheckInPage>>(route('GetCheckIns'), { params: query })),

  /** The scan box: checks in the attendee of the event that has the typed code. */
  checkInByCode: async (eventId: number, input: CheckInCodeInput): Promise<ApiResult<CheckInAttendee>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CheckInAttendee>>(route('CheckIn'), input, { params: { eventId } })),

  /** The row action Check In. */
  checkIn: async (eventId: number, id: number): Promise<ApiResult<CheckInAttendee>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<CheckInAttendee>>(route('CheckInAttendee'), undefined, { params: { eventId, id } })),

  /** The row action Undo Check-In. */
  undo: async (eventId: number, id: number): Promise<ApiResult<CheckInAttendee>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<CheckInAttendee>>(route('UndoCheckIn'), undefined, { params: { eventId, id } })),
}
