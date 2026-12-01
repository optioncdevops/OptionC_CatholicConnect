import type { RouteObject } from 'react-router-dom'

/** Payment Settings (`/payment-settings`, Admin, menu 225 under Settings): the organisation's MattMoney settings. */
export const paymentSettingsRoutes: RouteObject[] = [
  { path: 'payment-settings', lazy: async () => ({ Component: (await import('../pages/PaymentSettingsPage')).default }) },
]
