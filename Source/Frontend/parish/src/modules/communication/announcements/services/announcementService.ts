import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Announcement, AnnouncementInput, AnnouncementLookup, AnnouncementQuery, AnnouncementRow, AnnouncementUpdateInput } from '../types/Announcement.types'

const route = (action: string) => apiPath('parish', 'Announcement', action)

/**
 * Announcements (Parish API, `AnnouncementController`, feature 21): the announcements the signed-in user may see (the parish's own and the diocese's addressed
 * to the parish level; the rule runs on the server with the role of the token), paged on the server; only the author or the Pastor changes or deletes one (P54, P66).
 */
export const announcementService = {
  list: async (query: AnnouncementQuery): Promise<ApiResult<PagedResult<AnnouncementRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AnnouncementRow>>>(route('GetAnnouncements'), { params: query })),

  get: async (id: number): Promise<ApiResult<Announcement>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Announcement>>(route('GetAnnouncement'), { params: { id } })),

  /** The audiences the parish may address (Post To). */
  options: async (): Promise<ApiResult<AnnouncementLookup[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AnnouncementLookup[]>>(route('GetAnnouncementOptions'))),

  create: async (input: AnnouncementInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveAnnouncement'), input)),

  update: async (input: AnnouncementUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateAnnouncement'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteAnnouncement'), { params: { id } })),
}