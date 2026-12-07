import type { RouteObject } from 'react-router-dom'

/** The sign-in screen that asks for a reset link: a person who is already signed in is sent away from it (`RedirectIfSignedIn`, defect D55). */
export const passwordGuestRoutes: RouteObject[] = [
  { path: '/forgot-password', lazy: async () => ({ Component: (await import('../pages/ForgotPasswordPage')).default }) },
]

/** The page that opens from the link of the reset mail: it stays reachable with or without a session. */
export const passwordLinkRoutes: RouteObject[] = [
  { path: '/reset-password', lazy: async () => ({ Component: (await import('../pages/ResetPasswordPage')).default }) },
]
