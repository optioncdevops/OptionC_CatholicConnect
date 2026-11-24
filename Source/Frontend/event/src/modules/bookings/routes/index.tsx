import type { RouteObject } from 'react-router-dom'

/**
 * The Bookings screens of the participant portal, all behind the sign-in guard of the router: the checkout (`/checkout`), the confirmation
 * (`/booking-confirmation`), the payment return (`/payment-return`), the tickets (`/booking-tickets`), My Events (`/my-events`) and Edit My Details (`/edit-my-details`). Identity travels in the router state (rule F-22).
 */
export const bookingRoutes: RouteObject[] = [
  { path: 'checkout', lazy: async () => ({ Component: (await import('../pages/BookingCheckoutPage')).default }) },
  { path: 'booking-confirmation', lazy: async () => ({ Component: (await import('../pages/BookingConfirmationPage')).default }) },
  { path: 'payment-return', lazy: async () => ({ Component: (await import('../pages/PaymentReturnPage')).default }) },
  { path: 'booking-tickets', lazy: async () => ({ Component: (await import('../pages/BookingTicketsPage')).default }) },
  { path: 'my-events', lazy: async () => ({ Component: (await import('../pages/BookingListPage')).default }) },
  { path: 'edit-my-details', lazy: async () => ({ Component: (await import('../pages/BookingEditPage')).default }) },
]
