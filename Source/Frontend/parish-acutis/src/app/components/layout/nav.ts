import type { LucideIcon } from 'lucide-react'
import { Building, CalendarDays, Church, ClipboardCheck, Database, Landmark, LayoutDashboard, ShieldCheck, Users } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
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
  { label: 'User Details', to: '/user-details', icon: Users, section: 'People' },
  { label: 'User Rights', to: '/user-rights', icon: ShieldCheck },
  { label: 'Data Acquisition', to: '/data-acquisition', icon: Database, section: 'Administration' },
  { label: 'Liturgy Calendar', to: '/liturgy-calendar', icon: CalendarDays },
]
