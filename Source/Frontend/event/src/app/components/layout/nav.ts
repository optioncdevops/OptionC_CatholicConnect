import type { LucideIcon } from 'lucide-react'
import type { NavActiveFor } from './navActive'
import { CalendarDays, LayoutDashboard } from 'lucide-react'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/** The sidebar of the Event app. A module adds its entry here when it gets a route. */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Events', to: '/events', icon: CalendarDays },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/events': ['/orders', '/marketing', '/send-invitations'],
  '/badges': ['/badge-templates', '/add-badge-template'],
  '/surveys': ['/survey-results'],
  '/attendees': ['/import-attendees'],
  '/contact-directory': ['/add-contact', '/edit-contact'],
  '/live-streaming': ['/add-live-stream', '/edit-live-stream'],
  '/event-evaluations': ['/evaluate-event', '/event-evaluation-results'],
}
