import { useSession } from '@app/stores/sessionStore'
import { currentSeminaryId } from '../access'
import { db } from '../db'
import type { NotificationEntry } from '../model'
import { ok } from '../respond'

export interface NotificationList {
  items: NotificationEntry[]
  unread: number
}

/** The notifications of the signed-in person: a seminarian gets only his own; staff get the seminary's staff notifications. */
const ofSeminary = () => {
  const key = useSession.getState().user?.id ?? ''
  const seminarian = key.startsWith('seminarian-')
  return db.notifications.filter((item) => item.seminaryId === currentSeminaryId() && (seminarian ? item.accountKey === key : item.accountKey === null))
}

export const notificationApi = {
  list: () => {
    const items = ofSeminary().sort((a, b) => b.at.localeCompare(a.at))
    return ok<NotificationList>({ items, unread: items.filter((item) => !item.read).length })
  },
  markRead: (id: number) => {
    const item = db.notifications.find((entry) => entry.id === id)
    if (item) item.read = true
    return ok(null, 'Updated Successfully.')
  },
  markAllRead: () => {
    ofSeminary().forEach((item) => { item.read = true })
    return ok(null, 'Updated Successfully.')
  },
}
