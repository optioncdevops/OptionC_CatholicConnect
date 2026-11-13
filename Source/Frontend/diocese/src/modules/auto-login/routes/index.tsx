import type { RouteObject } from 'react-router-dom'

/** The public landing page of "sign in as" (outside the signed-in layout, like the sign-in page): the Acutis portal opens it with a single-use transfer id. */
export const autoLoginRoutes: RouteObject[] = [
  { path: '/auto-login', lazy: async () => ({ Component: (await import('../pages/AutoLoginPage')).default }) },
]
