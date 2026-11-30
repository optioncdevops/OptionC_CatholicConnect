import type { RouteObject } from 'react-router-dom'

/** The Support page (menu feature 57): the message to OptionC support, sent through the Diocese API's forwarder to the legacy school system. */
export const supportRoutes: RouteObject[] = [
  { path: 'support', lazy: async () => ({ Component: (await import('../pages/SupportPage')).default }) },
]
