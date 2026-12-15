import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { Activity, BookMarked, BookOpenText, Building, CalendarDays, Church, ClipboardCheck, ClipboardList, Database, Gavel, Handshake, Landmark, LayoutDashboard, ListChecks, RefreshCw, School, Settings, ShieldCheck, ThumbsUp, Users, UsersRound } from '@app/components/icons/fontAwesome'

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
  { label: 'Institutions', to: '/institutions', icon: School },
  { label: 'User Details', to: '/user-details', icon: Users, section: 'People' },
  { label: 'User Rights', to: '/user-rights', icon: ShieldCheck },
  { label: 'Data Acquisition', to: '/data-acquisition', icon: Database, section: 'Administration' },
  { label: 'Liturgy Calendar', to: '/liturgy-calendar', icon: CalendarDays },
  { label: 'CFR Sync', to: '/cfr-sync', icon: RefreshCw },
  { label: 'AI Customers', to: '/ai-customers', icon: Activity, section: 'AI Integration' },
  { label: 'AI Usage', to: '/ai-usage', icon: ClipboardList },
  { label: 'AI Keys', to: '/ai-keys', icon: ShieldCheck },
  { label: 'AI Providers & Models', to: '/ai-providers', icon: Database },
  { label: 'AI Knowledge', to: '/ai-knowledge', icon: BookOpenText },
  { label: 'AI Rules', to: '/ai-rules', icon: Gavel },
  { label: 'AI FAQ', to: '/ai-faq', icon: BookMarked },
  { label: 'AI Settings', to: '/ai-settings', icon: Settings },
  { label: 'AI Security', to: '/ai-security', icon: ShieldCheck },
  { label: 'AI Customer Report', to: '/ai-customer-report', icon: UsersRound },
  { label: 'AI Feedback', to: '/ai-feedback', icon: ThumbsUp },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/ai-customers': ['/ai-customer-users'],
  '/ai-faq': ['/ai-questions'],
  '/ai-knowledge': ['/ai-knowledge-version', '/ai-knowledge-page', '/ai-knowledge-freshness'],
}
