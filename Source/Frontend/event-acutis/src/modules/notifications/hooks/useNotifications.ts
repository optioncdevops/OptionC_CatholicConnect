import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { notificationService } from '../services/notificationService'
import type { NotificationQuery } from '../types/Notification.types'

/** Query keys of the notifications module. */
export const notificationKeys = {
  all: ['notifications'] as const,
  list: (query: NotificationQuery) => ['notifications', 'list', query] as const,
  summary: ['notifications', 'summary'] as const,
}

/** One page of the notifications; the previous rows stay while the next page loads. */
export const useNotificationList = (query: NotificationQuery) =>
  useQuery({ queryKey: notificationKeys.list(query), queryFn: () => notificationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The unread count and the latest five for the bell; only while signed in. */
export const useNotificationSummary = () => {
  const token = useSession((s) => s.token)
  return useQuery({ queryKey: notificationKeys.summary, queryFn: () => notificationService.summary(), select: (result) => result.data, enabled: token !== null })
}

/** Marks one notification read, then refetches the list and the bell. */
export function useMarkNotificationRead() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => notificationService.markRead(id),
    onSuccess: () => client.invalidateQueries({ queryKey: notificationKeys.all }),
  })
}
