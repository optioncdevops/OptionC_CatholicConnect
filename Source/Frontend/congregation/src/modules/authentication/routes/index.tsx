import type { RouteObject } from 'react-router-dom'

/** The public screens of the portal (outside the signed-in layout): Sign In, Forgot Password and Reset Password (the link of the mail). */
export const authenticationRoutes: RouteObject[] = [
  { path: '/login', lazy: async () => ({ Component: (await import('../pages/LoginPage')).default }) },
  { path: '/forgot-password', lazy: async () => ({ Component: (await import('../pages/ForgotPasswordPage')).default }) },
  { path: '/reset-password', lazy: async () => ({ Component: (await import('../pages/ResetPasswordPage')).default }) },
]
