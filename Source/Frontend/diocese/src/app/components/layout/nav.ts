import type { LucideIcon } from 'lucide-react'
import { Church, House, Landmark, LayoutDashboard, Map, Puzzle } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
}

/**
 * The sidebar of the Diocese app in prototype mode. A signed-in user of the Diocese API gets the menu of the role from the API instead
 * (`Diocese.ModuleFeature`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Diocese', to: '/diocese', icon: Landmark },
  { label: 'Vicariate', to: '/vicariates', icon: Map },
  { label: 'Parish', to: '/parishes', icon: Church },
  { label: 'Mission Parish', to: '/mission-parishes', icon: House },
  { label: 'Components', to: '/components', icon: Puzzle },
]
