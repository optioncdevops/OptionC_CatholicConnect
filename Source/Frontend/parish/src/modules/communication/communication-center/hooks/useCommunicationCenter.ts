import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { communicationCenterService, type PrayerList } from '../services/communicationCenterService'
import type { CenterNotificationQuery, CommunicationQuery, PastorPostQuery } from '../types/CommunicationCenter.types'

/** Query keys of the Communication Center (every key starts with `all`, so one invalidation reloads the page). */
export const communicationCenterKeys = {
  all: ['communication-center'] as const,
  preferences: () => [...communicationCenterKeys.all, 'preferences'] as const,
  prayers: (list: PrayerList, query: CommunicationQuery) => [...communicationCenterKeys.all, 'prayers', list, query] as const,
  conversations: (query: CommunicationQuery) => [...communicationCenterKeys.all, 'conversations', query] as const,
  messages: (id: number, query: CommunicationQuery) => [...communicationCenterKeys.all, 'messages', id, query] as const,
  newsletters: () => [...communicationCenterKeys.all, 'newsletters'] as const,
  notifications: (query: CenterNotificationQuery) => [...communicationCenterKeys.all, 'notifications', query] as const,
  notificationSummary: () => [...communicationCenterKeys.all, 'notification-summary'] as const,
}

/** The alert preferences and news categories of the signed-in user. */
export const usePreferences = () =>
  useQuery({ queryKey: communicationCenterKeys.preferences(), queryFn: () => communicationCenterService.preferences(), select: (result) => result.data })

/** One prayer list (the wall, mine, or the clergy list); the clergy list answers 403 to a member, so it is not retried. */
export const usePrayers = (list: PrayerList, query: CommunicationQuery) =>
  useQuery({ queryKey: communicationCenterKeys.prayers(list, query), queryFn: () => communicationCenterService.prayers(list, query), select: (result) => result.data, retry: list !== 'GetClergyPrayerRequests', placeholderData: keepPreviousData })

/** The conversations the signed-in user may see. */
export const useConversations = (query: CommunicationQuery) =>
  useQuery({ queryKey: communicationCenterKeys.conversations(query), queryFn: () => communicationCenterService.conversations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The pastor and associate pastors a new message can go to (they change rarely, so kept for five minutes). */
export const useMessageRecipients = () =>
  useQuery({ queryKey: [...communicationCenterKeys.all, 'recipients'] as const, queryFn: () => communicationCenterService.recipients(), select: (result) => result.data, staleTime: 5 * 60 * 1000 })

/** The messages of the open conversation (nothing while none is open). */
export const useConversationMessages = (id: number | null, query: CommunicationQuery) =>
  useQuery({ queryKey: communicationCenterKeys.messages(id ?? 0, query), queryFn: () => communicationCenterService.messages({ ...query, id: id ?? 0 }), select: (result) => result.data, enabled: id !== null })

/** One page of the pastor letters or the parish bulletins. */
export const usePastorPosts = (query: PastorPostQuery) =>
  useQuery({ queryKey: [...communicationCenterKeys.all, 'pastor-posts', query] as const, queryFn: () => communicationCenterService.pastorPosts(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The tile count of the Pastor And Bulletin tab and whether the user may publish. */
export const usePastorPostSummary = () =>
  useQuery({ queryKey: [...communicationCenterKeys.all, 'pastor-post-summary'] as const, queryFn: () => communicationCenterService.pastorPostSummary(), select: (result) => result.data })

/** The newsletter publications with the subscriptions of the signed-in user. */
export const useNewsletterSubscriptions = () =>
  useQuery({ queryKey: communicationCenterKeys.newsletters(), queryFn: () => communicationCenterService.newsletters(), select: (result) => result.data })

/** The notifications of the signed-in user. */
export const useCenterNotifications = (query: CenterNotificationQuery) =>
  useQuery({ queryKey: communicationCenterKeys.notifications(query), queryFn: () => communicationCenterService.notifications(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The unread notification count. */
export const useNotificationSummary = () =>
  useQuery({ queryKey: communicationCenterKeys.notificationSummary(), queryFn: () => communicationCenterService.notificationSummary(), select: (result) => result.data })

/** A change of the Communication Center: answers with the `ApiResult` for the toast and reloads the page's data. */
export function useCommunicationAction<TInput, TData>(action: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: action,
    // Also the bell of the top bar (`notificationKeys.all` of the notifications module): opening a conversation marks its notifications read.
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: communicationCenterKeys.all }), client.invalidateQueries({ queryKey: ['notifications'] })]),
  })
}
