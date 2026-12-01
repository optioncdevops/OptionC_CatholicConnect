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
 * The static sidebar of the Seminary app, shown only before a menu is loaded. A signed-in user gets the menu of the role with the session (Phase 0 role
 * matrix, narrowed by User Rights; the prototype layer builds it until the Seminary API sends it).
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own: the key is the route of the menu link, the value the routes of those
 * pages. The route guard of the portal uses the same list, so a page here is open to whoever has the menu.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/admissions': ['/add-application', '/review-application'],
  '/seminarians': ['/seminarian-profile'],
  '/evaluations': ['/evaluation-details', '/evaluation-report'],
  '/academics': ['/course-grades', '/transcript-report'],
  '/internships': ['/placement-details'],
  '/milestones': ['/petition-details'],
  '/my-evaluations': ['/my-self-evaluation', '/my-evaluation-report'],
  '/reports': ['/report-preview'],
}
