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
 * The sidebar of the Congregation app when no session menu is stored. A signed-in user of the Congregation API gets the menu of the role from the API instead
 * (`Congregation.ModuleFeature`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/** The routes of the menu pages as `Congregation.ModuleFeature` sends them (the pages ask `useFeatureAccess` with these). */
export const PORTAL_PATHS = Object.freeze({
  dashboard: '/',
  dioceses: '/dioceses',
  houses: '/houses',
  members: '/members',
  formation: '/formation',
  assignments: '/assignments',
  absences: '/away-and-abroad',
  works: '/works',
  parishes: '/parishes',
  users: '/users',
  profile: '/profile',
} as const)
