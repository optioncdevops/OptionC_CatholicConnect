import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { notificationService, parishNotificationService } from '../services/notificationService'
import type { NotificationSaveInput, ParishNotificationInput, ParishNotificationQuery } from '../types/Notification.types'
import { toNotificationFormData, toNotificationSummaries } from '../utils/notificationUtils'

/** Query keys of the Notification pages: one place, so a mutation invalidates exactly what it changed. */
export const notificationKeys = {
  all: ['notifications'] as const,
  list: () => ['notifications', 'list'] as const,
  form: (id: number) => ['notifications', 'form', id] as const,
  parishes: ['notifications', 'parishes'] as const,
  parishList: (query: ParishNotificationQuery) => ['notifications', 'parishes', 'list', query] as const,
  parishDetail: (id: number) => ['notifications', 'parishes', 'detail', id] as const,
  parishOptions: ['notifications', 'parish-options'] as const,
}

/** The sent notifications. The legacy API cannot page, so the list comes whole (bounded: the user's notifications that end within the last 7 days or later). */
export const useNotificationList = () =>
  useQuery({ queryKey: notificationKeys.list(), queryFn: () => notificationService.list(), select: (result) => toNotificationSummaries(result.data) })

/** The form's options and, for an edit (`id`), the notification; not fetched while `enabled` is false (the parish form is shown). */
export const useNotificationForm = (id: number | undefined, enabled = true) =>
  useQuery({ queryKey: notificationKeys.form(id ?? 0), queryFn: () => notificationService.form(id), select: (result) => toNotificationFormData(result.data), enabled })

/** An add or update answers with the `ApiResult` for the page's toast. */
export function useSaveNotification() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: NotificationSaveInput) => notificationService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: notificationKeys.all }),
  })
}

/** Cancels one notification; answers with the `ApiResult` for the page's toast. */
export function useCancelNotification() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => notificationService.cancel(id),
    onSuccess: () => client.invalidateQueries({ queryKey: notificationKeys.all }),
  })
}

/** One page of the parish notifications; a page, sort or search change keeps the previous rows while loading. */
export const useParishNotificationList = (query: ParishNotificationQuery) =>
  useQuery({ queryKey: notificationKeys.parishList(query), queryFn: () => parishNotificationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One parish notification, fetched while an id is given (the view dialog is open). */
export const useParishNotification = (id: number | undefined) =>
  useQuery({ queryKey: notificationKeys.parishDetail(id ?? 0), queryFn: () => parishNotificationService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The vicariates and parishes of the parish form. */
export const useParishNotificationOptions = () =>
  useQuery({ queryKey: notificationKeys.parishOptions, queryFn: () => parishNotificationService.options(), select: (result) => result.data })

/** Sends a parish notification; answers with the `ApiResult` for the page's toast. */
export function useSendParishNotification() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishNotificationInput) => parishNotificationService.send(input),
    onSuccess: () => client.invalidateQueries({ queryKey: notificationKeys.parishes }),
  })
}

/** Cancels one parish notification; answers with the `ApiResult` for the page's toast. */
export function useCancelParishNotification() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => parishNotificationService.cancel(id),
    onSuccess: () => client.invalidateQueries({ queryKey: notificationKeys.parishes }),
  })
}
