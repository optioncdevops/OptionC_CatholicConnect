import { Bell } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { Badge, IconButton, MenuDropdown, Icon } from '@app/components/ui'
import { useMarkNotificationRead, useNotificationSummary } from '../hooks/useNotifications'

const BELL_TITLE = 'Notifications'

/** The bell of the portal header: the unread count and the latest five notifications; a pick marks it read, the last item opens the whole list. */
export function NotificationBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { data } = useNotificationSummary()
  const markRead = useMarkNotificationRead()
  //#endregion

  //#region Functions
  const unread = data?.unreadCount ?? 0
  const items = [
    ...(data?.latest ?? []).map((row) => ({
      key: `n${String(row.id)}`,
      id: `menuItemNotification${String(row.id)}`,
      label: row.title,
      onSelect: () => {
        if (row.isRead) return
        markRead.mutate(row.id, { onError: (e) => { notify.failure(BELL_TITLE, e) } })
      },
    })),
    { key: 'all', id: 'menuItemViewAllNotifications', label: 'View All Notifications', icon: <Icon as={Bell} />, onSelect: () => { void navigate('/notifications') } },
  ]
  //#endregion

  //#region Render
  return (
    <MenuDropdown
      id="menuNotifications"
      items={items}
      render={(props) => (
        <>
          <IconButton id="ibtnNotifications" label="Notifications" icon={<Icon as={Bell} />} {...props} />
          {unread > 0 && <Badge tone="primary">{unread}</Badge>}
        </>
      )}
    />
  )
  //#endregion
}
