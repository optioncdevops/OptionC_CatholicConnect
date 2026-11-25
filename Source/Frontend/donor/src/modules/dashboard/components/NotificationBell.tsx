import { useMemo } from 'react'
import { Bell, UsersRound } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { Text } from '@app/components/layout'
import { Icon, IconButton, MenuDropdown, type MenuItemDef } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { useDashboardNotifications } from '../hooks/useDashboard'
import { DASHBOARD_PATHS, DASHBOARD_ROLES } from '../utils/dashboardUtils'

/**
 * The notification bell of the Donor app header (P7-16; legacy layout bell, role 3 only): the donor's open, unread group invitations, a count
 * badge, the header "{n} New Notification" and one entry per invitation that opens `/groups` (where the invitation is accepted and marked read).
 * Read again each time a page opens, never polled. Nothing is drawn for another role. The router passes it to the layout's header slot.
 */
export function NotificationBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const roleId = useSession((state) => state.user?.roleId)
  const isDonor = roleId === DASHBOARD_ROLES.donor
  const { data } = useDashboardNotifications(pathname, isDonor)
  //#endregion

  //#region States
  const count = data?.totalCount ?? 0
  const items = useMemo<MenuItemDef[]>(() => (data?.items ?? []).map((item) => ({
    key: `invitation-${String(item.groupId)}`,
    id: `menuItemNotification${String(item.groupId)}`,
    label: `Group Invitation: Please Accept Our Invitation. From ${formatDate(item.invitedOn)}`,
    icon: <Icon as={UsersRound} />,
    onSelect: () => { void navigate(DASHBOARD_PATHS.groups) },
  })), [data, navigate])
  //#endregion

  //#region Render
  if (!isDonor) return null
  return (
    <MenuDropdown
      id="menuNotifications"
      items={items}
      header={<Text weight="semibold">{`${String(count)} New Notification`}</Text>}
      render={(props) => <IconButton id="ibtnNotifications" label={`Notifications (${String(count)})`} badge={count} icon={<Icon as={Bell} />} {...props} />}
    />
  )
  //#endregion
}
