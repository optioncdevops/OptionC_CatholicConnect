import type { RouteObject } from 'react-router-dom'

/** The public sign-up page (outside the signed-in layout, like the sign-in page). */
export const signUpRoutes: RouteObject[] = [
  { path: '/sign-up', lazy: async () => ({ Component: (await import('../pages/SignUpPage')).default }) },
]
