import { notificationApi } from '@prototype/api/notificationApi'
import { preferencesApi } from '@prototype/api/preferencesApi'
import type { NotificationPreferences } from '@prototype'

/** The signed-in person's notifications and notification preferences. Answers from the prototype layer until the Seminary API exists. */
export const notificationsService = {
  list: () => notificationApi.list(),
  markRead: (id: number) => notificationApi.markRead(id),
  markAllRead: () => notificationApi.markAllRead(),
  preferences: () => preferencesApi.get(),
  savePreferences: (preferences: NotificationPreferences) => preferencesApi.save(preferences),
}
