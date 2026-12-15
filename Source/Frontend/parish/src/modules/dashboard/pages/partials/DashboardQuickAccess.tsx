import { Icon } from '@app/components/ui'
import { Stack } from '@app/components/layout'
import { ActionTileGrid, SectionHeading } from '@app/components/portal'
import { useSession } from '@app/stores/sessionStore'
import { visibleShortcuts } from '../../utils/dashboardUtils'

/**
 * Quick Access, the last section of the dashboard: a standalone heading and premium shortcut tiles set straight on the page (no card around them), all the same size with a theme-coloured icon and a readable title, hover lift and a keyboard
 * focus ring (the shared `ActionTileGrid`, each one a link). The menu the API sent with the session decides what is shown (the route and the right are the menu's, nothing is configured here), and the API checks the right again when the
 * page loads. The section is left out when the role has none of them.
 */
export function DashboardQuickAccess() {
  //#region Hooks
  const menu = useSession((state) => state.menu)
  //#endregion

  //#region Render
  const shortcuts = visibleShortcuts(menu)
  if (shortcuts.length === 0) return null

  return (
    <Stack as="section" id="sectionDashboardQuickAccess" aria-labelledby="hdgDashboardQuickAccess" gap={4}>
      <SectionHeading id="hdgDashboardQuickAccess" title="Quick Access" description="Jump straight to what you use most." />
      <ActionTileGrid id="gridDashboardShortcuts" items={shortcuts.map((shortcut) => ({ id: shortcut.id, label: shortcut.label, icon: <Icon as={shortcut.icon} size="md" />, to: shortcut.path }))} />
    </Stack>
  )
  //#endregion
}
