import type { RouteObject } from 'react-router-dom'

/** The Pastor Message screen (menu feature 91). */
export const pastorMessageRoutes: RouteObject[] = [
  { path: 'pastor-message', lazy: async () => ({ Component: (await import('../pages/PastorMessagePage')).default }) },
]