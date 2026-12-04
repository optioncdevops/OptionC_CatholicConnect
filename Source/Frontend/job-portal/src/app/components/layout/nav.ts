import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { LayoutDashboard } from '@app/components/icons/fontAwesome'

export interface NavItem {
  label: string
  to: string
  icon: AppIconComponent
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/**
 * The sidebar of the Job Portal app, the same for every portal role while the app has only the dashboard (JP0). The Job Portal API sends no menu with
 * the session, so the layout shows this list. A module adds its entry here when it gets a route (the job pages come with JP1).
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {}
