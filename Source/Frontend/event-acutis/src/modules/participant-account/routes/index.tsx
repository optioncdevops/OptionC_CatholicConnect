import type { RouteObject } from 'react-router-dom'

/** The account screens a visitor opens without signing in: `/sign-in` and `/sign-up`. */
export const participantAccountRoutes: RouteObject[] = [
  { path: 'sign-in', lazy: async () => ({ Component: (await import('../pages/SignInPage')).default }) },
  { path: 'sign-up', lazy: async () => ({ Component: (await import('../pages/SignUpPage')).default }) },
]

/** The account screens of a signed-in participant (the router wraps them in the sign-in guard): `/verify-email` and `/change-password`. */
export const participantAccountProtectedRoutes: RouteObject[] = [
  { path: 'verify-email', lazy: async () => ({ Component: (await import('../pages/VerifyEmailPage')).default }) },
  { path: 'change-password', lazy: async () => ({ Component: (await import('../pages/ChangePasswordPage')).default }) },
]
