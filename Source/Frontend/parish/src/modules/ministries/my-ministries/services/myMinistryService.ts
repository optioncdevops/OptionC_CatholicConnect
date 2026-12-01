import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MyMinistry, MyMinistryActivity, MyMinistryCard, MyMinistryMeeting, MyMinistryMeetingRow, MyMinistryQuery } from '../types/MyMinistry.types'

const route = (action: string) => apiPath('parish', 'MyMinistry', action)

/**
 * The Groups page (Parish API, `MyMinistryController`, feature 102, reads only): the signed-in user's ministries. The user and the parish are the token's,
 * never sent; every read of one ministry answers 404 (or an empty page) unless the user is an active member of it. Every method but the file read returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const myMinistryService = {
  list: async (): Promise<ApiResult<MyMinistryCard[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyMinistryCard[]>>(route('GetMyMinistries'))),

  get: async (id: number): Promise<ApiResult<MyMinistry>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyMinistry>>(route('GetMyMinistry'), { params: { id } })),

  activities: async (query: MyMinistryQuery): Promise<ApiResult<PagedResult<MyMinistryActivity>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyMinistryActivity>>>(route('GetMyMinistryActivities'), { params: query })),

  meetings: async (query: MyMinistryQuery): Promise<ApiResult<PagedResult<MyMinistryMeetingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyMinistryMeetingRow>>>(route('GetMyMinistryMeetings'), { params: query })),

  meeting: async (ministryId: number, id: number): Promise<ApiResult<MyMinistryMeeting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyMinistryMeeting>>(route('GetMyMinistryMeeting'), { params: { ministryId, id } })),

  /** One attachment of a meeting as a PDF file. */
  attachment: async (ministryId: number, meetingId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetMyMinistryAttachment'), { params: { ministryId, meetingId, id }, responseType: 'blob' }),
}
