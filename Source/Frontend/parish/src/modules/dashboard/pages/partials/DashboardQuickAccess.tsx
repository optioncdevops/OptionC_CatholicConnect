import { Icon } from '@app/components/ui'
import { ActionPillList } from '@app/components/portal'
import { useSession } from '@app/stores/sessionStore'
import { visibleShortcuts } from '../../utils/dashboardUtils'

/**
 * Quick Access: compact pill shortcuts right under the welcome (no heading, no card; the list is named Quick Access for assistive technology), each a link with a theme-tinted round icon and a short label (the shared `ActionPillList`),
 * wrapping to as many lines as the width needs. The menu the API sent with the session decides what is shown (the route and the right are the menu's, nothing is configured here), and the API checks the right again when the page loads.
 * Nothing is drawn when the role has none of them.
 */
export function DashboardQuickAccess() {
  //#region Hooks
  const menu = useSession((state) => state.menu)
  //#endregion

  //#region Render
  const shortcuts = visibleShortcuts(menu)
  if (shortcuts.length === 0) return null

  return <ActionPillList id="listDashboardShortcuts" label="Quick Access" items={shortcuts.map((shortcut) => ({ id: shortcut.id, label: shortcut.label, icon: <Icon as={shortcut.icon} size="sm" />, to: shortcut.path }))} />
  //#endregion
}
