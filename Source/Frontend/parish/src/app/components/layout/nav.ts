import type { LucideIcon } from 'lucide-react'
import { Church, LayoutDashboard, Puzzle } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
}

/** The sidebar of the Parish app. A module adds its entry here when it gets a route. */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Parishes', to: '/parishes', icon: Church },
  { label: 'Components', to: '/components', icon: Puzzle },
]
