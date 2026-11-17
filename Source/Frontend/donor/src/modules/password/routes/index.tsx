import type { RouteObject } from 'react-router-dom'

/** The public password screens (outside the signed-in layout, like the sign-in page): ask for a link, and choose the new password from the link of the mail. */
export const passwordPublicRoutes: RouteObject[] = [
  { path: '/forgot-password', lazy: async () => ({ Component: (await import('../pages/ForgotPasswordPage')).default }) },
  { path: '/reset-password', lazy: async () => ({ Component: (await import('../pages/ResetPasswordPage')).default }) },
]

/** The change password page of the signed-in user (inside the layout). */
export const passwordRoutes: RouteObject[] = [
  { path: 'change-password', lazy: async () => ({ Component: (await import('../pages/ChangePasswordPage')).default }) },
]
