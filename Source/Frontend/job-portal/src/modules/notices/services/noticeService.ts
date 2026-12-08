import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { NoticeQuery, NoticeRow, UnreadNoticeCount } from '../types/Notice.types'

const route = (action: string) => apiPath('jobPortal', 'Notice', action)

/**
 * The in-app notices of the signed-in account (Job Portal API, `NoticeController`, any current account; only the recipient reaches a notice, PHASE.md JP5
 * D5-11): the list, the unread count (the bell), mark one read and mark all read. The sentences are built by the API.
 */
export const noticeService = {
  /** One page of notices, newest first. */
  list: async (query: NoticeQuery): Promise<ApiResult<PagedResult<NoticeRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<NoticeRow>>>(route('GetNotices'), { params: query })),

  /** The count of unread notices. */
  unreadCount: async (): Promise<ApiResult<UnreadNoticeCount>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<UnreadNoticeCount>>(route('GetUnreadNoticeCount'))),

  /** Marks one notice read (404 for another account's notice). */
  markRead: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('MarkNoticeRead'), undefined, { params: { id } })),

  /** Marks every notice of the account read. */
  markAllRead: async (): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('MarkAllNoticesRead'))),
}
