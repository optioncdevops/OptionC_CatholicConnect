import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { Building, CalendarDays, Church, ClipboardCheck, Database, Handshake, Landmark, LayoutDashboard, ListChecks, RefreshCw, ShieldCheck, Users } from '@app/components/icons/fontAwesome'

export interface NavItem {
  label: string
  to: string
  icon: AppIconComponent
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/**
 * The sidebar of the Parish Acutis app in prototype mode. A signed-in user of the Parish Acutis API gets the menu of the role from the API
 * instead (`ParishAcutis.ModuleFeature`, grouped by `buildNav`). A module adds its entry here when it gets a route.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
  { label: 'Diocese', to: '/diocese-details', icon: Landmark, section: 'Organization' },
  { label: 'Parish', to: '/parish-details', icon: Church },
  { label: 'Congregations', to: '/congregations', icon: Building },
  { label: 'Congregation Requests', to: '/congregation-requests', icon: ClipboardCheck },
  { label: 'Organizations', to: '/organizations', icon: Handshake },
  { label: 'Organization Rights', to: '/organization-access-rights', icon: ListChecks },
  { label: 'User Details', to: '/user-details', icon: Users, section: 'People' },
  { label: 'User Rights', to: '/user-rights', icon: ShieldCheck },
  { label: 'Data Acquisition', to: '/data-acquisition', icon: Database, section: 'Administration' },
  { label: 'Liturgy Calendar', to: '/liturgy-calendar', icon: CalendarDays },
  { label: 'CFR Sync - Diocese', to: '/cfr-sync-diocese', icon: RefreshCw },
  { label: 'CFR Sync - Parish', to: '/cfr-sync-parish', icon: RefreshCw },
  { label: 'CFR Sync Queue', to: '/cfr-sync-queue', icon: ListChecks },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {}
