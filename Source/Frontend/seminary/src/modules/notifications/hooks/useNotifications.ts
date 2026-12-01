import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { notificationsService } from '../services/notificationsService'
import type { NotificationPreferences } from '../types/Notifications.types'

export const notificationsKeys = {
  list: (userId: string, seminaryId: number) => ['notifications', 'list', userId, seminaryId] as const,
  preferences: (userId: string) => ['notifications', 'preferences', userId] as const,
}

const useIdentity = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useNotificationList() {
  const { userId, seminaryId } = useIdentity()
  return useQuery({ queryKey: notificationsKeys.list(userId, seminaryId), queryFn: () => notificationsService.list(), select: (result) => result.data, enabled: seminaryId > 0 })
}

/** Marks one notification (an id) or all of them (null) as read; this page and the bell of the top bar read again. */
export function useMarkRead() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number | null) => (id === null ? notificationsService.markAllRead() : notificationsService.markRead(id)),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: ['notifications'] }), client.invalidateQueries({ queryKey: ['portal-shell', 'notifications'] })])
    },
  })
}

export function usePreferences() {
  const { userId } = useIdentity()
  return useQuery({ queryKey: notificationsKeys.preferences(userId), queryFn: () => notificationsService.preferences(), select: (result) => result.data })
}

export function useSavePreferences() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (preferences: NotificationPreferences) => notificationsService.savePreferences(preferences),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: ['notifications', 'preferences'] }) },
  })
}
