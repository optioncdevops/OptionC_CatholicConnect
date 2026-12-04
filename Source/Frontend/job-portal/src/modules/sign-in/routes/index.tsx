import type { RouteObject } from 'react-router-dom'

/**
 * The public pages of the sign-in flow (outside the signed-in layout): the CFR launch `/sso/authorization?code=...`, the No Access page of a person with no
 * account in Catholic Connect and the sign-in page `RequireAuth` sends a visitor without a session to.
 */
export const signInRoutes: RouteObject[] = [
  { path: '/sso/authorization', lazy: async () => ({ Component: (await import('../pages/LaunchPage')).default }) },
  { path: '/no-access', lazy: async () => ({ Component: (await import('../pages/NoAccessPage')).default }) },
  { path: '/login', lazy: async () => ({ Component: (await import('../pages/SignInPage')).default }) },
]

/** The signed-in pages of the sign-in flow (inside the layout): Choose Your Account. */
export const accountRoutes: RouteObject[] = [
  { path: 'choose-account', lazy: async () => ({ Component: (await import('../pages/ChooseAccountPage')).default }) },
]
