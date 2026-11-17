import type { RouteObject } from 'react-router-dom'

/** The sign-in page of the Donor app (outside the signed-in layout); `RequireAuth` sends a visitor without a session here. */
export const signInRoutes: RouteObject[] = [
  { path: '/login', lazy: async () => ({ Component: (await import('../pages/SignInPage')).default }) },
]
