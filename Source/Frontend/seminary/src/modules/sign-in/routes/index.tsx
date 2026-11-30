import type { RouteObject } from 'react-router-dom'

/** The sign-in page (public). */
export const signInRoute: RouteObject = {
  path: '/login',
  lazy: async () => ({ Component: (await import('../pages/LoginPage')).default }),
}

/** Choose Seminary: after sign-in, for a person linked to two or more seminaries (signed in, outside the portal frame). */
export const chooseSeminaryRoute: RouteObject = {
  path: '/choose-seminary',
  lazy: async () => ({ Component: (await import('../pages/ChooseSeminaryPage')).default }),
}
