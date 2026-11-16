import type { LucideIcon } from 'lucide-react'
import { LayoutDashboard } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/**
 * The sidebar of the Donor app when the API sent no menu (prototype mode). A signed-in user of the Donor API gets the menu of the role from
 * the API instead (`Donor.Menu_List`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]
