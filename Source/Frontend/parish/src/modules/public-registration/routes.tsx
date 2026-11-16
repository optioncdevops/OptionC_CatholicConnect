import type { RouteObject } from 'react-router-dom'

/** The public online registration (`/register?key=`), outside the sign-in like the login page. */
export const publicRegistrationRoute: RouteObject = {
  path: '/register',
  lazy: async () => ({ Component: (await import('./pages/PublicRegistrationPage')).default }),
}
