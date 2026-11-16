import type { RouteObject } from 'react-router-dom'

/**
 * The Promotions screens (the Events right, feature 3; no menu entry: the event page links to them): Marketing (`/marketing?eventId=12`) and Send
 * Invitations (`/send-invitations?eventId=12`); without an event each page shows the event picker.
 */
export const promotionRoutes: RouteObject[] = [
  { path: 'marketing', lazy: async () => ({ Component: (await import('../pages/MarketingPage')).default }) },
  { path: 'send-invitations', lazy: async () => ({ Component: (await import('../pages/SendInvitationsPage')).default }) },
]
