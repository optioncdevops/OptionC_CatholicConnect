import type { LucideIcon } from 'lucide-react'
import { CalendarDays, Church, HandHeart, LayoutDashboard, Puzzle } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
}

/** The sidebar. A module adds its entry here when it gets a route. */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Parishes', to: '/parishes', icon: Church },
  { label: 'Events', to: '/events', icon: CalendarDays },
  { label: 'Donors', to: '/donors', icon: HandHeart },
  { label: 'Components', to: '/components', icon: Puzzle },
]
