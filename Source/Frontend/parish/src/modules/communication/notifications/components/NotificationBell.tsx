import { Bell, BellRing, ListChecks } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Icon, IconButton, MenuDropdown, type MenuItemDef } from '@app/components/ui'
import { useMarkNotificationRead, useNotificationSummary } from '../hooks/useNotifications'
import type { NotificationRow } from '../types/Notification.types'
import { NOTIFICATIONS_PATH, notificationTarget } from '../utils/notificationUtils'

const TITLE = 'Notifications'

/**
 * The bell of the top bar (legacy header notifications): the unread count on the corner and a menu with the five newest unread notifications and
 * "View All Notifications". Opening a notification marks it read and goes to its page (the Registrations screen for a register request). The router
 * passes it to the layout of the Parish app.
 */
export function NotificationBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { data } = useNotificationSummary()
  const markRead = useMarkNotificationRead()
  //#endregion

  //#region Handlers
  const open = (row: NotificationRow) => {
    markRead.mutate(row.id, { onError: (e) => { notify.failure(TITLE, e) } })
    void navigate(notificationTarget(row))
  }
  //#endregion

  //#region Render
  const count = data?.unreadCount ?? 0
  const items: MenuItemDef[] = [
    ...(data?.latest ?? []).map((row) => ({ key: `notification-${String(row.id)}`, id: `menuItemNotification${String(row.id)}`, label: row.title, icon: <Icon as={BellRing} />, onSelect: () => { open(row) } })),
    { key: 'all', id: 'menuItemViewAllNotifications', label: 'View All Notifications', icon: <Icon as={ListChecks} />, onSelect: () => { void navigate(NOTIFICATIONS_PATH) } },
  ]

  return (
    <MenuDropdown
      id="menuNotifications"
      header={(
        <Stack gap={0}>
          <Text weight="semibold">{TITLE}</Text>
          <Text size="xs" tone="muted">{count > 0 ? `${String(count)} Unread` : 'No Unread Notifications'}</Text>
        </Stack>
      )}
      items={items}
      render={(props) => <IconButton id="ibtnNotifications" label={count > 0 ? `${TITLE}, ${String(count)} Unread` : TITLE} badge={count} icon={<Icon as={Bell} size="md" />} {...props} />}
    />
  )
  //#endregion
}
