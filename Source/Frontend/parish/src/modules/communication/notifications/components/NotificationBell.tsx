import { Bell } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Icon, IconButton } from '@app/components/ui'
import { MenuDropdown, type MenuItemDef } from '@app/components/ui/MenuDropdown'
import { useMarkNotificationRead, useNotificationSummary } from '../hooks/useNotifications'
import { COMMUNICATION_CENTER_PATH, notificationTarget } from '../utils/notificationUtils'

const TITLE = 'Notifications'

/**
 * The bell of the top bar: the unread count on the corner; a click opens a menu of the five newest unread notifications (a pick marks it read and opens it),
 * and View More opens the Communication Center (owner request 2026-12-14; the Communication Center is also on the menu). The router passes it to the layout of the Parish app.
 */
export function NotificationBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { data } = useNotificationSummary()
  const markRead = useMarkNotificationRead()
  //#endregion

  //#region Render
  const count = data?.unreadCount ?? 0
  const latest = data?.latest ?? []
  const items: MenuItemDef[] = [
    ...(latest.length === 0
      ? [{ key: 'none', label: 'No New Notifications', disabled: true, onSelect: () => undefined }]
      : latest.map((row) => ({
          key: String(row.id),
          id: `menuItemNotification${String(row.id)}`,
          label: row.title,
          description: row.fromName ?? undefined,
          onSelect: () => { markRead.mutate(row.id); void navigate(notificationTarget(row)) },
        }))),
    { key: 'viewMore', id: 'menuItemNotificationsViewMore', label: 'View More', onSelect: () => { void navigate(COMMUNICATION_CENTER_PATH) } },
  ]
  return (
    <MenuDropdown
      id="menuNotifications"
      header={count > 0 ? `${TITLE} (${String(count)} Unread)` : TITLE}
      items={items}
      render={(trigger) => (
        <IconButton
          id="ibtnNotifications"
          label={count > 0 ? `${TITLE}, ${String(count)} Unread` : TITLE}
          badge={count}
          icon={<Icon as={Bell} size="md" />}
          {...trigger}
        />
      )}
    />
  )
  //#endregion
}
