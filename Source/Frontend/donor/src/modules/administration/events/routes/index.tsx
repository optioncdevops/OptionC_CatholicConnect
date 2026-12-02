import type { RouteObject } from 'react-router-dom'

/**
 * The event screens (inside the layout): `/events` by role (the Admin list of menu 205 or the donor cards of menu 306), the Admin edit form
 * (the id in `location.state`; events are added in the Event app, review 2026-12-01), the event details (`{ eventId }` in `location.state`), Upcoming Events and Event Settings (Admin, menu 209).
 */
export const eventRoutes: RouteObject[] = [
  { path: 'events', lazy: async () => ({ Component: (await import('../pages/EventsByRolePage')).default }) },
  { path: 'events/edit', lazy: async () => ({ Component: (await import('../pages/EventFormPage')).default }) },
  { path: 'event-details', lazy: async () => ({ Component: (await import('../pages/EventDetailsPage')).default }) },
  { path: 'upcoming-events', lazy: async () => ({ Component: (await import('../pages/UpcomingEventsPage')).default }) },
  { path: 'event-settings', lazy: async () => ({ Component: (await import('../pages/EventSettingsPage')).default }) },
]
