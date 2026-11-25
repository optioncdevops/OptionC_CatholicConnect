import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { CalendarDays, LayoutDashboard } from '@app/components/icons/fontAwesome'

export interface NavItem {
  label: string
  to: string
  icon: AppIconComponent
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
  // Every page of an event's tab row belongs to Events, so the sidebar highlight stays on Events while one event is worked on.
  '/events': [
    '/event-settings',
    '/checklist',
    '/speakers',
    '/add-speaker',
    '/edit-speaker',
    '/sponsors',
    '/add-sponsor',
    '/edit-sponsor',
    '/photo-gallery',
    '/live-streaming',
    '/add-live-stream',
    '/edit-live-stream',
    '/registration-form',
    '/tickets',
    '/add-ticket',
    '/edit-ticket',
    '/discounts',
    '/add-discount',
    '/edit-discount',
    '/orders',
    '/attendees',
    '/add-attendee',
    '/edit-attendee',
    '/import-attendees',
    '/check-in',
    '/badges',
    '/badge-templates',
    '/add-badge-template',
    '/marketing',
    '/send-invitations',
    '/budgets',
    '/add-budget',
    '/edit-budget',
    '/donations',
    '/in-kind-gifts',
  ],
  '/surveys': ['/survey-results'],
  '/contact-directory': ['/add-contact', '/edit-contact'],
  '/live-streaming': ['/add-live-stream', '/edit-live-stream'],
  '/event-evaluations': ['/evaluate-event', '/event-evaluation-results'],
}
