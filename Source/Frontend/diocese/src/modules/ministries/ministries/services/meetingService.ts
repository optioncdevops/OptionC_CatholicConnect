import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Meeting, MeetingInput, MeetingOptions, MeetingSummary } from '../types/Meeting.types'
import type { ActivityOwnerConfig } from '../utils/activityUtils'
import { MEETING_FIELD_LIMITS } from '../validators/Meeting.validator'

/** The meeting controller of the owner; a program has none, so asking for it is a programming error. */
const route = (owner: ActivityOwnerConfig, action: string) => apiPath('diocese', owner.meetingController ?? '', action)

/**
 * The minutes of meeting of a ministry body (Diocese API: `CouncilMeetingController`, `CommissionMeetingController`, `AssociationMeetingController`, `CommunityMeetingController`,
 * one shared implementation behind them): the list is paged, sorted and searched on the server (rule F-14), ids travel in the query string, the ministry id travels in the query of a
 * list and in the body of an add, and an attachment travels as multipart with the one PDF file. Every method returns an `ApiResult` with the API's message (rule F-11), except
 * `downloadAttachment`, which is the PDF file itself.
 */
export const meetingService = {
  list: async (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery): Promise<ApiResult<PagedResult<MeetingSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MeetingSummary>>>(route(owner, 'GetMeetings'), { params: { ...query, ownerId } })),

  get: async (owner: ActivityOwnerConfig, id: number): Promise<ApiResult<Meeting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Meeting>>(route(owner, 'GetMeeting'), { params: { id } })),

  /** The ministry's facts and the active members matching `search` (at most the search page size) for the responsible-person select. */
  options: async (owner: ActivityOwnerConfig, ownerId: number, search: string): Promise<ApiResult<MeetingOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MeetingOptions>>(route(owner, 'GetMeetingOptions'), { params: { ownerId, search: search === '' ? undefined : search, pageSize: MEETING_FIELD_LIMITS.searchRows } })),

  /** Adds a meeting to the ministry; the answer's data is the new id. */
  create: async (owner: ActivityOwnerConfig, ownerId: number, input: MeetingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(owner, 'SaveMeeting'), { ...input, ownerId })),

  update: async (owner: ActivityOwnerConfig, id: number, input: MeetingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(owner, 'UpdateMeeting'), { ...input, id })),

  remove: async (owner: ActivityOwnerConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(owner, 'DeleteMeeting'), { params: { id } })),

  /** Uploads one PDF attachment to a saved meeting; the answer's data is the new attachment id (201). */
  uploadAttachment: async (owner: ActivityOwnerConfig, meetingId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(owner, 'SaveMeetingAttachment'), toFormData({ meetingId, file }))),

  removeAttachment: async (owner: ActivityOwnerConfig, meetingId: number, attachmentId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(owner, 'DeleteMeetingAttachment'), { params: { meetingId, attachmentId } })),

  /** An attachment as a file (it needs the bearer token, so a link cannot fetch it); the file of another meeting or diocese is a 404. */
  downloadAttachment: async (owner: ActivityOwnerConfig, meetingId: number, attachmentId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route(owner, 'GetMeetingAttachment'), { params: { meetingId, attachmentId }, responseType: 'blob' }),
}
