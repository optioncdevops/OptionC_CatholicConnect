import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { NOTIFICATION_TYPES } from '@prototype/api/preferencesApi'
import type { NotificationEntry, NotificationFilters, NotificationPreferences, NotificationType } from '../types/Notifications.types'

export const NOTIFICATION_PATHS = { list: '/notifications', preferences: '/notification-preferences' } as const

export { NOTIFICATION_TYPES }

/** Status colours shared by every module: grey new, blue in progress, amber waiting, green done, red returned. */
export const TYPE_TONE: Record<NotificationType, BadgeTone> = {
  Application: 'neutral', Task: 'info', 'Due Date': 'warning', 'Sent Back': 'warning', Released: 'success', Acknowledged: 'success', Milestone: 'gold', Status: 'primary',
}

export const TYPE_OPTIONS: FieldOption[] = NOTIFICATION_TYPES.map((type) => ({ value: type, label: type }))

export const READ_OPTIONS: FieldOption[] = [{ value: 'unread', label: 'Unread' }, { value: 'read', label: 'Read' }]

export const EMPTY_NOTIFICATION_FILTERS: NotificationFilters = { type: null, status: null }

export const filterNotifications = (rows: readonly NotificationEntry[], filters: NotificationFilters): NotificationEntry[] =>
  rows.filter((row) => (!filters.type || row.type === filters.type) && (!filters.status || (filters.status === 'read') === row.read))

/** The preferences with one choice of one type changed. */
export const togglePreference = (preferences: NotificationPreferences, type: NotificationType, channel: 'inApp' | 'email', on: boolean): NotificationPreferences =>
  ({ ...preferences, [type]: { ...preferences[type], [channel]: on } })

/** What each type of notification is about, shown under its name. */
export const TYPE_DESCRIPTION: Record<NotificationType, string> = {
  Application: 'A new application arrived, or a man was admitted.',
  Task: 'A task was assigned to you.',
  'Due Date': 'A due date is near or overdue.',
  'Sent Back': 'An evaluation draft was sent back to the Formator.',
  Released: 'An evaluation or transcript was released to the sponsor.',
  Acknowledged: 'The sponsor acknowledged a released evaluation.',
  Milestone: 'A milestone petition changed (votes, decision, ceremony).',
  Status: 'A leave, return, withdrawal or other change of status was recorded.',
}
