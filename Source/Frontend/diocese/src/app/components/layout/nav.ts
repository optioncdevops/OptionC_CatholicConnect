import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { Church, HeartPulse, House, Landmark, LayoutDashboard, Map } from '@app/components/icons/fontAwesome'

export interface NavItem {
  label: string
  to: string
  icon: AppIconComponent
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/**
 * The sidebar of the Diocese app in prototype mode. A signed-in user of the Diocese API gets the menu of the role from the API instead
 * (`Diocese.ModuleFeature`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
  { label: 'Diocese Health Dashboard', to: '/diocese-health-dashboard', icon: HeartPulse },
  { label: 'Diocese', to: '/diocese', icon: Landmark, section: 'Organization' },
  { label: 'Deanery', to: '/vicariates', icon: Map },
  { label: 'Parish', to: '/parishes', icon: Church },
  { label: 'Cluster', to: '/clusters', icon: House },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/school-reports': ['/school-report', '/school-days', '/ad-hoc-reports', '/add-ad-hoc-report', '/edit-ad-hoc-report'],
  '/file-library': ['/add-file', '/edit-file'],
  '/training': ['/add-training-event', '/edit-training-event', '/training-attendance', '/training-registrations'],
  '/religious-men': ['/add-religious-man', '/edit-religious-man'],
  '/religious-women': ['/add-religious-woman', '/edit-religious-woman'],
  '/parishes': ['/parish-profile', '/import-parish'],
  '/vicariates': ['/import-vicariate'],
  '/staff': ['/import-staff'],
  '/catholic-schools': ['/catholic-school-details'],
  '/circulars': ['/circular-acknowledgments'],
  '/reports/institutions': ['/reports/institution-compliance'],
}

/**
 * Prototype menu entry (sample data, no API), appended after the menu the API sends until the backend of the Diocese Health Dashboard is approved and its
 * `Diocese.ModuleFeature` row exists. Remove this constant and its use in `useNavNodes` (AppLayout) then.
 */
export const PROTOTYPE_NAV = { label: 'Diocese Health Dashboard', to: '/diocese-health-dashboard', icon: 'HeartPulse' } as const
