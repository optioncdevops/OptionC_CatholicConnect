import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { AttendeeDetail, AttendeeEventPick, AttendeeEventPickQuery, AttendeeInput, AttendeePage, AttendeeQuery, ImportResult } from '../types/Attendee.types'

const route = (action: string) => apiPath('event', 'Attendee', action)

/**
 * Attendees (Event API, `AttendeeController`): the attendees of one event of the signed-in user's parish. The event and the attendee ids travel
 * in the query string, a save is JSON, the import is multipart (part `file`); the parish, the user, the source, the ticket number and the
 * attendee code are never sent. The list is paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the
 * API's message (rule F-11), except `importTemplate`, the Excel file itself.
 */
export const attendeeService = {
  list: async (query: AttendeeQuery): Promise<ApiResult<AttendeePage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AttendeePage>>(route('GetAttendees'), { params: query })),

  /** One attendee with the event's questions and tickets; `id` 0 gives the blank add form. */
  get: async (eventId: number, id: number): Promise<ApiResult<AttendeeDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AttendeeDetail>>(route('GetAttendeeById'), { params: { eventId, id } })),

  /** Adds an attendee (201); the answer's data is the new attendee id. */
  create: async (eventId: number, input: AttendeeInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveAttendee'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: AttendeeInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateAttendee'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteAttendee'), { params: { eventId, id } })),

  /** The Excel import template of the event (it needs the bearer token, so it is fetched as a blob). */
  importTemplate: async (eventId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetImportTemplate'), { params: { eventId }, responseType: 'blob' }),

  /** Imports the attendees of an `.xlsx` file (201 with the counts; a 422 carries the row errors), the part name is `file`. */
  importFile: async (eventId: number, file: File): Promise<ApiResult<ImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ImportResult>>(route('ImportAttendees'), toFormData({ file }), { params: { eventId } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: AttendeeEventPickQuery): Promise<ApiResult<PagedResult<AttendeeEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AttendeeEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
