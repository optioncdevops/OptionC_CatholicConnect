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
 * The sidebar of the Parish app in prototype mode. A signed-in user of the Parish API gets the menu of the role from the API instead
 * (`Parish.ModuleFeature`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/institution-report': ['/institution-compliance'],
  '/document-library': ['/add-library-document', '/edit-library-document', '/document-categories', '/document-reports', '/document-form-builder', '/document-form-submissions'],
}
