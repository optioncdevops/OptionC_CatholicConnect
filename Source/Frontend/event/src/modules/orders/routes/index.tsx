import type { RouteObject } from 'react-router-dom'

const registrationsPage = async () => ({ Component: (await import('../pages/RegistrationsPage')).default })

/**
 * The Registrations screen (the Orders are read only; the right is the Registration Form feature, decision P5-16): the orders, the attendees, the check-in and the badges of one event
 * on one page (`/orders?eventId=12`, or the event picker; `/attendees`, `/check-in` and `/badges` open the same page, so each role reaches it through the menu entry it holds).
 */
export const orderRoutes: RouteObject[] = [
  { path: 'orders', lazy: registrationsPage },
  { path: 'attendees', lazy: registrationsPage },
  { path: 'check-in', lazy: registrationsPage },
  { path: 'badges', lazy: registrationsPage },
]
