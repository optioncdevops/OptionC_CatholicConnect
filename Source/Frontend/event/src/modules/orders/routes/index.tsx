import type { RouteObject } from 'react-router-dom'

/**
 * The Orders screen (read only; the right is the Registration Form feature, decision P5-16): the bookings of one event
 * (`/orders?eventId=12`, or the event picker).
 */
export const orderRoutes: RouteObject[] = [
  { path: 'orders', lazy: async () => ({ Component: (await import('../pages/OrderListPage')).default }) },
]
