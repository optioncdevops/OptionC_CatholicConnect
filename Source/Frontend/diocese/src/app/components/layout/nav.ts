import type { LucideIcon } from 'lucide-react'
import { Landmark, LayoutDashboard, Puzzle } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
}

/** The sidebar of the Diocese app. A module adds its entry here when it gets a route. */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Diocese', to: '/diocese', icon: Landmark },
  { label: 'Components', to: '/components', icon: Puzzle },
]
