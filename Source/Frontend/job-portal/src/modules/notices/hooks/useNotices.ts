import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { noticeService } from '../services/noticeService'
import type { NoticeQuery } from '../types/Notice.types'
import { NOTICE_LIMITS } from '../validators/Notice.validator'

/** Query keys of the notices module; the list key holds the whole query. */
export const noticeKeys = {
  all: ['notices'] as const,
  list: (query: NoticeQuery) => ['notices', 'list', query] as const,
  unreadCount: ['notices', 'unread-count'] as const,
}

/** One page of notices. */
export const useNoticeList = (query: NoticeQuery) =>
  useQuery({ queryKey: noticeKeys.list(query), queryFn: () => noticeService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** The unread count of the bell: read every 60 seconds while the tab is visible (not in the background) and again when the window gets the focus. */
export const useUnreadNoticeCount = () =>
  useQuery({
    queryKey: noticeKeys.unreadCount,
    queryFn: noticeService.unreadCount,
    select: (result) => result.data.count,
    refetchInterval: NOTICE_LIMITS.unreadRefreshMs,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
  })

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: noticeKeys.all })
}

export function useMarkNoticeRead() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => noticeService.markRead(id), onSuccess: refresh })
}

export function useMarkAllNoticesRead() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (): Promise<ApiResult<number | null>> => noticeService.markAllRead(), onSuccess: refresh })
}
