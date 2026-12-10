import type { RouteObject } from 'react-router-dom'

/**
 * The public screens of the portal (outside the signed-in layout): Sign In, Choose Your Institution (after a sign-in or a CFR launch of an account with several
 * institutions), Forgot Password, Set Password (the link of the invitation and of the forgot password mail) and the CFR launch (`/sso/authorization?code=...`).
 */
export const authenticationRoutes: RouteObject[] = [
  { path: '/login', lazy: async () => ({ Component: (await import('../pages/LoginPage')).default }) },
  { path: '/choose-institution', lazy: async () => ({ Component: (await import('../pages/ChooseInstitutionPage')).default }) },
  { path: '/forgot-password', lazy: async () => ({ Component: (await import('../pages/ForgotPasswordPage')).default }) },
  { path: '/set-password', lazy: async () => ({ Component: (await import('../pages/SetPasswordPage')).default }) },
  { path: '/sso/authorization', lazy: async () => ({ Component: (await import('../pages/CfrLaunchPage')).default }) },
]
