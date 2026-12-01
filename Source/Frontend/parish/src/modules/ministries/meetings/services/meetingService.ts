import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Meeting, MeetingInput, MeetingKind, MeetingOptions, MeetingQuery, MeetingRow, MeetingUpdateInput } from '../types/Meeting.types'
import { MEETING_KINDS } from '../utils/meetingUtils'

const route = (kind: MeetingKind, action: string) => apiPath('parish', MEETING_KINDS[kind].controller, action)

/**
 * Minutes of meeting (Parish API, `CouncilMeetingController`, `AssociationMeetingController`, `CommunityMeetingController` over `MeetingControllerBase`): one
 * controller per ministry kind, so the right is the ministry page's (decision P44). The list is paged, searched and sorted on the server; ids travel in the
 * query string; a save is JSON; an attachment is one multipart PDF file, read back as a file (never a path). The parish is never sent. Every method but the
 * file read returns an `ApiResult` with the API's message (rule F-11).
 */
export const meetingService = {
  list: async (kind: MeetingKind, query: MeetingQuery): Promise<ApiResult<PagedResult<MeetingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MeetingRow>>>(route(kind, 'GetMeetings'), { params: query })),

  get: async (kind: MeetingKind, id: number): Promise<ApiResult<Meeting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Meeting>>(route(kind, 'GetMeeting'), { params: { id } })),

  /** The ministry (name, establishment date, status) and the responsible person choices. */
  options: async (kind: MeetingKind, ministryId: number): Promise<ApiResult<MeetingOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MeetingOptions>>(route(kind, 'GetMeetingOptions'), { params: { ministryId } })),

  /** One attachment as a PDF file. */
  attachment: async (kind: MeetingKind, meetingId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route(kind, 'GetMeetingAttachment'), { params: { meetingId, id }, responseType: 'blob' }),

  /** Saves a new meeting; the answer's data is the new id (201). */
  create: async (kind: MeetingKind, input: MeetingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMeeting'), input)),

  /** Uploads one PDF file to a meeting; the answer's data is the new attachment id (201). */
  uploadAttachment: async (kind: MeetingKind, meetingId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMeetingAttachment'), toFormData({ meetingId, file }))),

  update: async (kind: MeetingKind, input: MeetingUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateMeeting'), input)),

  remove: async (kind: MeetingKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMeeting'), { params: { id } })),

  removeAttachment: async (kind: MeetingKind, meetingId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMeetingAttachment'), { params: { meetingId, id } })),
}
