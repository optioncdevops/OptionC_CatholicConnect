import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { notificationService } from '../services/notificationService'
import type { NotificationQuery } from '../types/Notification.types'

/** How often the bell asks for the unread count (one minute; the legacy asked on every page load). */
const SUMMARY_REFRESH_MS = 60_000

/** Query keys of the Notifications module: one place, so a change refreshes the bell and the list together. The list key holds the whole query. */
export const notificationKeys = {
  all: ['notifications'] as const,
  list: (query: NotificationQuery) => ['notifications', 'list', query] as const,
  summary: ['notifications', 'summary'] as const,
}

/** One page of the list; the previous rows stay on screen while the next page loads. */
export const useNotificationList = (query: NotificationQuery) =>
  useQuery({ queryKey: notificationKeys.list(query), queryFn: () => notificationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The unread count and the newest unread notifications of the bell, refreshed every minute. */
export const useNotificationSummary = () =>
  useQuery({ queryKey: notificationKeys.summary, queryFn: notificationService.summary, select: (result) => result.data, refetchInterval: SUMMARY_REFRESH_MS })

/** Every change answers with the `ApiResult` for the toast and refreshes the bell and the list. */
function useNotificationMutation<TInput, TResult>(action: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: action, onSuccess: () => { void client.invalidateQueries({ queryKey: notificationKeys.all }) } })
}

/** Marks one notification read. */
export const useMarkNotificationRead = () => useNotificationMutation((id: number) => notificationService.markRead(id))

/** Marks every notification of the user read. */
export const useMarkAllNotificationsRead = () => useNotificationMutation(() => notificationService.markAllRead())

/** Deletes one notification. */
export const useDeleteNotification = () => useNotificationMutation((id: number) => notificationService.remove(id))
