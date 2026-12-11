import { Icon } from '@app/components/ui'
import { Card, ShortcutGrid } from '@app/components/workspace'
import { useSession } from '@app/stores/sessionStore'
import { visibleShortcuts } from '../../utils/dashboardUtils'

/**
 * Quick Access: a grid of icon-and-label shortcuts to the pages the role's menu holds, as quiet bordered tiles with a theme-coloured icon (the shared `ShortcutGrid`: neutral surface, visible hover and
 * keyboard focus, 44 px targets, each one a link). The menu the API sent with the session decides what is shown (the route and the right are the menu's, nothing is configured here), and the API checks
 * the right again when the page loads. The panel is left out when the role has none of them.
 */
export function DashboardQuickAccess() {
  //#region Hooks
  const menu = useSession((state) => state.menu)
  //#endregion

  //#region Render
  const shortcuts = visibleShortcuts(menu)
  if (shortcuts.length === 0) return null

  return (
    <Card id="cardDashboardQuickAccess" title="Quick Access" header="band">
      <ShortcutGrid id="gridDashboardShortcuts" items={shortcuts.map((shortcut) => ({ id: shortcut.id, label: shortcut.label, icon: <Icon as={shortcut.icon} size="sm" />, to: shortcut.path }))} />
    </Card>
  )
  //#endregion
}
