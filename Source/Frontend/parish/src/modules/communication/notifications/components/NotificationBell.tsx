import { Bell } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Icon, IconButton } from '@app/components/ui'
import { useNotificationSummary } from '../hooks/useNotifications'
import { COMMUNICATION_CENTER_PATH } from '../utils/notificationUtils'

const TITLE = 'Notifications'

/**
 * The bell of the top bar: the unread count on the corner; a click opens the Messages tab of the Communication Center (`/communication-center/messages`, owner requests 2026-12-09 and 2026-12-11; before,
 * it opened a menu of the five newest unread notifications). The router passes it to the layout of the Parish app.
 */
export function NotificationBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { data } = useNotificationSummary()
  //#endregion

  //#region Render
  const count = data?.unreadCount ?? 0
  return (
    <IconButton
      id="ibtnNotifications"
      label={count > 0 ? `${TITLE}, ${String(count)} Unread` : TITLE}
      badge={count}
      icon={<Icon as={Bell} size="md" />}
      onClick={() => { void navigate(COMMUNICATION_CENTER_PATH) }}
    />
  )
  //#endregion
}
