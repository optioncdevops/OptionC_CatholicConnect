import type { RouteObject } from 'react-router-dom'

const promotionsPage = async () => ({ Component: (await import('../pages/PromotionsPage')).default })

/**
 * The Promotions screen (the Events right, feature 3; no menu entry: the event page links to it): Promotion Links and Send Invitations are sections of one page, opened
 * by `/marketing?eventId=12` or `/send-invitations?eventId=12` (the old addresses keep working); without an event the page shows the event picker.
 */
export const promotionRoutes: RouteObject[] = [
  { path: 'marketing', lazy: promotionsPage },
  { path: 'send-invitations', lazy: promotionsPage },
]
