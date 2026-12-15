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
 * The static sidebar of the Seminary app, shown only before a menu is loaded. A signed-in user gets the menu the Seminary API sends with the session
 * (`Seminary.ModuleFeature`, narrowed by User Rights).
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own: the key is the route of the menu link, the value the routes of those
 * pages. The route guard of the portal uses the same list, so a page here is open to whoever has the menu.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/admissions': ['/add-application', '/edit-application', '/review-application'],
  '/user-details': ['/seminarians', '/seminarian-profile', '/add-staff', '/edit-staff'],
  '/evaluations': ['/open-cycle', '/evaluation-details', '/evaluation-report'],
  '/academics': ['/course-grades', '/course-enroll', '/transcript-report'],
  '/internships': ['/add-placement', '/edit-placement', '/placement-details'],
  '/milestones': ['/petition-details'],
}
