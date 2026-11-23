import type { RouteObject } from 'react-router-dom'

/** The sign-in page of the Donor app and the CFR launch page `/sso/authorization?code=...` (outside the signed-in layout); `RequireAuth` sends a visitor without a session here. */
export const signInRoutes: RouteObject[] = [
  { path: '/sso/authorization', lazy: async () => ({ Component: (await import('../pages/LaunchPage')).default }) },
  { path: '/login', lazy: async () => ({ Component: (await import('../pages/SignInPage')).default }) },
]
