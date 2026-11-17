import type { RouteObject } from 'react-router-dom'

/** The Subscribe page of a donor (inside the layout; the menu path `/subscription`). */
export const subscriptionRoutes: RouteObject[] = [
  { path: 'subscription', lazy: async () => ({ Component: (await import('../pages/SubscriptionPage')).default }) },
]
