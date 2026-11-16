import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Announcement, AnnouncementAudience, AnnouncementInput, AnnouncementQuery, AnnouncementSummary } from '../types/Announcement.types'

const route = (action: string) => apiPath('diocese', 'Announcement', action)

/**
 * The announcements of the signed-in user's diocese (Diocese API, `AnnouncementController`): the list is paged, sorted and searched on the server (rule F-14), ids travel in the
 * query string. The diocese, the user and the visibility rule are never sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const announcementService = {
  /** The announcements the user may see: the current ones, or the previous ones when the query has a date range (a Read Only user is refused). */
  list: async (query: AnnouncementQuery): Promise<ApiResult<PagedResult<AnnouncementSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AnnouncementSummary>>>(route('GetAnnouncements'), { params: query })),

  get: async (id: number): Promise<ApiResult<Announcement>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Announcement>>(route('GetAnnouncement'), { params: { id } })),

  /** The Post To options: the four special audiences, then the roles the diocese can address (a bounded list, returned whole). */
  options: async (): Promise<ApiResult<AnnouncementAudience[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AnnouncementAudience[]>>(route('GetAnnouncementOptions'))),

  /** Adds an announcement; the answer's data is the new id. */
  create: async (input: AnnouncementInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveAnnouncement'), input)),

  /** Updates an announcement; only its author may (403 for anyone else). */
  update: async (id: number, input: AnnouncementInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateAnnouncement'), { ...input, id })),

  /** Deletes an announcement (a soft delete); only its author may. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteAnnouncement'), { params: { id } })),
}
