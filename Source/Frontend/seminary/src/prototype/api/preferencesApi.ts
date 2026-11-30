import { useSession } from '@app/stores/sessionStore'
import { writeAudit } from '../access'
import { db } from '../db'
import type { NotificationPreferences, NotificationType } from '../model'
import { ok, refuse } from '../respond'

/** The kinds of notification, in the order the preferences list them. */
export const NOTIFICATION_TYPES: readonly NotificationType[] = ['Application', 'Task', 'Due Date', 'Sent Back', 'Released', 'Acknowledged', 'Milestone', 'Status']

const defaults = (): NotificationPreferences =>
  Object.fromEntries(NOTIFICATION_TYPES.map((type) => [type, { inApp: true, email: true }])) as NotificationPreferences

const accountKey = () => useSession.getState().user?.id ?? ''

/** Notification Preferences of the signed-in account: in-app and e-mail (mock) per type; every type is on until the person changes it. */
export const preferencesApi = {
  get: () => {
    const key = accountKey()
    if (!key) return refuse(401, 'Your Session Has Ended. Please Sign In Again.')
    db.preferences[key] ??= defaults()
    return ok<NotificationPreferences>(db.preferences[key])
  },
  save: (preferences: NotificationPreferences) => {
    const key = accountKey()
    if (!key) return refuse(401, 'Your Session Has Ended. Please Sign In Again.')
    db.preferences[key] = preferences
    writeAudit('Edit', 'Notification Preferences', 'Own notification preferences changed.')
    return ok(null, 'Saved Successfully.')
  },
}
