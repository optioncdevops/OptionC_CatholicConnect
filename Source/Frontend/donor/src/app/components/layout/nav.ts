import type { LucideIcon } from 'lucide-react'
import { HandHeart, LayoutDashboard, Puzzle } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/** The sidebar of the Donor app. A module adds its entry here when it gets a route. */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Donors', to: '/donors', icon: HandHeart },
  { label: 'Components', to: '/components', icon: Puzzle },
]
